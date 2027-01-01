using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Game.Core;
using Game.Core.Net;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://0.0.0.0:5000");
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 1024); // so'rov tanasi kerak emas

// Cheklovlar IP bo'yicha. Mobil operatorlarda ko'p odam bitta IP ortida bo'ladi, shuning uchun keng olingan
int requestsPerMinute = Setting("RATE_PER_MINUTE", 600);
int accountsPerHour = Setting("ACCOUNTS_PER_HOUR", 30);
int socketsPerIp = Setting("SOCKETS_PER_IP", 40);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(IpOf(context),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = requestsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});
var newAccounts = PartitionedRateLimiter.Create<string, string>(ip => RateLimitPartition.GetFixedWindowLimiter(ip,
    _ => new FixedWindowRateLimiterOptions { PermitLimit = accountsPerHour, Window = TimeSpan.FromHours(1) }));
var friendRequests = PartitionedRateLimiter.Create<string, string>(token => RateLimitPartition.GetFixedWindowLimiter(token,
    _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
var sockets = new ConcurrentDictionary<string, int>();

var app = builder.Build();

// server nginx/Caddy (HTTPS) ortida tursa TRUST_PROXY=1: haqiqiy IP X-Forwarded-For dan olinadi
if (Environment.GetEnvironmentVariable("TRUST_PROXY") == "1")
    app.UseForwardedHeaders(new ForwardedHeadersOptions
    {
        ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
    });
app.UseRateLimiter();

// parol kodda turmasligi uchun ulanish satri muhit o'zgaruvchisidan olinadi
string connection = Environment.GetEnvironmentVariable("GAME_DB");
Db db = null;
if (string.IsNullOrWhiteSpace(connection))
{
    app.Logger.LogWarning("GAME_DB berilmagan: profillar saqlanmaydi");
}
else
{
    db = new Db(connection);
    await db.Init(); // parol yoki baza nomi xato bo'lsa, server shu yerda to'xtaydi
    app.Logger.LogInformation("Bazaga ulandi");
}

var lobby = new Lobby(app.Logger, db);
var google = new GoogleToken(Environment.GetEnvironmentVariable("GOOGLE_CLIENT_ID")
    ?? "369980863099-0fbfodp5buetbaruq4da6jak77i3j0v2.apps.googleusercontent.com");

// Google Play xaridlarini tekshirish: kalit fayli yo'li muhit o'zgaruvchisida (kod va GitHub'da turmaydi)
PlayStore playStore = null;
string playKey = Environment.GetEnvironmentVariable("GOOGLE_PLAY_KEY");
if (string.IsNullOrWhiteSpace(playKey)) app.Logger.LogWarning("GOOGLE_PLAY_KEY berilmagan: olmos sotuvi o'chiq");
else playStore = new PlayStore(File.ReadAllText(playKey), "com.uznovagames.ordenix", app.Logger);

// hisobni topadi yoki yaratadi; bitta IP dan juda ko'p yangi hisob ochib bo'lmaydi (null)
async Task<ProfileState> Account(HttpContext context, string token)
{
    if (!await db.Exists(token) && !newAccounts.AttemptAcquire(IpOf(context)).IsAcquired) return null;
    return await db.GetOrCreate(token);
}

app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(5), KeepAliveTimeout = TimeSpan.FromSeconds(10) });
app.MapGet("/", () => "Server ishlayapti");

app.MapGet("/me", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    // ?existing=1: kod bilan tiklash. Noto'g'ri kod yangi hisob ochmasligi kerak
    if (request.Query["existing"] == "1" && !await db.Exists(token)) return Results.NotFound();
    var profile = await Account(request.HttpContext, token);
    return profile is null ? Results.StatusCode(429) : ProfileText(profile);
});

app.MapPost("/me/name", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();

    string name = request.Query["name"].ToString().Trim();
    if (name.Length is < 3 or > 16 || !name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '_' or '\'' or '’')
        || !NameFilter.IsAllowed(name))
        return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    await db.Rename(profile.Id, name);
    profile.Name = name;
    return ProfileText(profile);
});

// ?switch=1: Google boshqa hisobga ulangan bo'lsa, shu qurilmani o'sha hisobga o'tkazadi
app.MapPost("/me/google", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    string idToken = request.Headers["X-Google-Token"].ToString();
    if (idToken.Length is 0 or > 4096) return Results.BadRequest();

    string nonce = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    string sub;
    try { sub = await google.Verify(idToken, nonce); }
    catch (Exception e)
    {
        app.Logger.LogError(e, "Google kalitlari olinmadi");
        return Results.StatusCode(503);
    }
    if (sub is null) return Results.Unauthorized();

    if (await Account(request.HttpContext, token) is null) return Results.StatusCode(429);
    var result = await db.LinkGoogle(token, sub, request.Query["switch"] == "1");
    if (result == Db.LinkResult.OtherAccount) return Results.Conflict();
    if (result == Db.LinkResult.AnotherGoogle) return Results.StatusCode(403);
    return ProfileText(await db.GetOrCreate(token));
});

app.MapPost("/me/delete", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (await db.Exists(token)) await db.Delete((await db.GetOrCreate(token)).Id);
    return Results.Ok();
});

// Play Store talabi: maxfiylik siyosati va hisobni o'chirish sahifalari (Pages.cs)
app.MapGet("/privacy", Pages.Privacy);
app.MapGet("/delete-account", Pages.DeleteAccount);

app.MapGet("/leaderboard", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    return Results.Text(await db.Leaderboard(profile.Id));
});

// qatorlar: tur (i = chaqiryapti, r = so'rov, f = do'st), id, ism, reyting
app.MapGet("/friends", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    var inviting = lobby.Inviting(profile.Id);
    var lines = (await db.Friends(profile.Id))
        .Select(f => (Kind: f.Kind == "f" && inviting.Contains(f.Id) ? "i" : f.Kind, f.Id, f.Name, f.Rating))
        .OrderBy(f => f.Kind == "i" ? 0 : f.Kind == "r" ? 1 : 2)
        .Select(f => $"{f.Kind}\t{f.Id}\t{f.Name}\t{f.Rating}\n");
    return Results.Text(string.Concat(lines));
});

app.MapPost("/friends/{action}", async (string action, HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!long.TryParse(request.Query["id"], out long other)) return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    if (other == profile.Id) return Results.BadRequest();
    if (action == "add" && !friendRequests.AttemptAcquire(token).IsAcquired) return Results.StatusCode(429);
    if (action == "add") return await db.AddFriend(profile.Id, other) ? Results.Ok() : Results.NotFound();
    if (action != "remove") return Results.NotFound();
    await db.RemoveFriend(profile.Id, other);
    return Results.Ok();
});

// kunlik vazifa mukofoti (kuniga bir marta)
app.MapPost("/me/quest", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!int.TryParse(request.Query["id"], out int quest) || quest < 0 || quest > Economy.QuestChest)
        return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    if (!await db.ClaimQuest(profile.Id, quest, Economy.DayOf(DateTime.UtcNow))) return Results.Conflict();
    return ProfileText(await db.GetOrCreate(token));
});

// tanga <-> olmos almashtirish; coins va gems = telefon bilgan balans
app.MapPost("/me/exchange", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!int.TryParse(request.Query["id"], out int offer) || offer < 0 || offer >= Economy.ExchangeCoins.Length
        || !int.TryParse(request.Query["coins"], out int coins) || !int.TryParse(request.Query["gems"], out int gems))
        return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    if (!await db.Exchange(profile.Id, offer, coins, gems)) return Results.Conflict();
    return ProfileText(await db.GetOrCreate(token));
});

// pulga olingan olmos: xarid Google'dan tekshirilmaguncha hech narsa berilmaydi
app.MapPost("/me/purchase", async (HttpRequest request) =>
{
    if (db is null || playStore is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    string product = request.Query["product"].ToString();
    int pack = Array.IndexOf(Economy.GemProducts, product);
    string purchase = request.Headers["X-Purchase-Token"].ToString();
    if (pack < 0 || purchase.Length is 0 or > 2000) return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);

    var (state, orderId) = await playStore.Check(product, purchase);
    if (state == PlayStore.State.Unavailable) return Results.StatusCode(503);
    if (state == PlayStore.State.Pending) return Results.StatusCode(202);
    if (state == PlayStore.State.Invalid) return Results.Conflict();

    await db.AddPurchase(profile.Id, purchase, product, Economy.GemPackSizes[pack], orderId);
    return ProfileText(await db.GetOrCreate(token));
});

// offline level yutildi. Olmos faqat pulga yoki tangaga almashtirib olinadi
app.MapPost("/me/reward", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!int.TryParse(request.Query["level"], out int level) || level < 1 || level > LevelCatalog.LevelCount
        || !long.TryParse(request.Query["seq"], out long seq) || seq < 1)
        return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    await db.ClaimReward(profile.Id, level, Economy.LevelReward(level), seq);
    return ProfileText(await db.GetOrCreate(token));
});

// level = telefon bilgan hozirgi daraja: so'rov takrorlansa, ikkinchi marta sotilmaydi
app.MapPost("/me/upgrade", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!int.TryParse(request.Query["id"], out int id) || id < 0 || id >= Economy.UpgradeCount
        || !int.TryParse(request.Query["level"], out int level) || level < 0 || level >= Economy.MaxLevel)
        return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    if (!Economy.IsOpen(id, profile.Levels)
        || !await db.BuyUpgrade(profile.Id, id, level, Economy.PriceOf(id, level)))
        return Results.Conflict();
    return ProfileText(await db.GetOrCreate(token));
});

app.MapPost("/me/skin", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!int.TryParse(request.Query["id"], out int skin) || skin < Economy.FreeSkins || skin >= Economy.SkinPrices.Length)
        return Results.BadRequest();

    var profile = await Account(request.HttpContext, token);
    if (profile is null) return Results.StatusCode(429);
    if (!profile.Owns(skin))
    {
        if (!await db.BuySkin(profile.Id, skin, Economy.SkinPrices[skin], skin == Economy.MilitarySkin))
            return Results.Conflict();
        profile = await db.GetOrCreate(token);
    }
    return ProfileText(profile);
});

app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }
    string token = TokenOf(context.Request);
    // baza bor serverda o'ynash uchun hisob shart (hisobsiz raqib boshqalarni mukofotsiz qoldirardi)
    if (db is not null && token is null)
    {
        context.Response.StatusCode = 401;
        return;
    }
    ProfileState profile = null;
    if (db is not null)
    {
        try { profile = await Account(context, token); }
        catch (Exception e) { app.Logger.LogError(e, "Profil o'qilmadi"); }
        if (profile is null)
        {
            context.Response.StatusCode = 429;
            return;
        }
    }

    // ?players=4: to'rt kishilik o'yin (hamma o'zi uchun); berilmasa 2 kishilik
    int players = OnlineSetup.Duel;
    if (context.Request.Query.ContainsKey("players")
        && (!int.TryParse(context.Request.Query["players"], out players) || !OnlineSetup.IsValidPlayerCount(players)))
    {
        context.Response.StatusCode = 400;
        return;
    }

    // ?friend=ID: faqat do'st bilan o'ynash
    long? friend = null;
    if (long.TryParse(context.Request.Query["friend"], out long friendId))
    {
        if (profile is null || !await db.AreFriends(profile.Id, friendId))
        {
            context.Response.StatusCode = 403;
            return;
        }
        friend = friendId;
    }

    string ip = IpOf(context);
    if (sockets.AddOrUpdate(ip, 1, (_, n) => n + 1) > socketsPerIp)
    {
        sockets.AddOrUpdate(ip, 0, (_, n) => n - 1);
        context.Response.StatusCode = 429;
        return;
    }
    try
    {
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var peer = new Peer(socket, token ?? Guid.NewGuid().ToString("N"), profile)
        {
            FriendId = friend,
            Players = players
        };
        await lobby.Join(peer, context.Request.Query["resume"] == "1");
        await peer.ReceiveLoop(context.RequestAborted);
        lobby.Leave(peer);
    }
    finally { sockets.AddOrUpdate(ip, 0, (_, n) => n - 1); }
});
app.Run();

// token sarlavhada keladi, chunki manzil (URL) server logiga yoziladi
static string TokenOf(HttpRequest request)
{
    string token = request.Headers["X-Token"].ToString();
    return token.Length is >= 32 and <= 64 && token.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? token : null;
}

static string IpOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "?";

static int Setting(string name, int fallback) =>
    int.TryParse(Environment.GetEnvironmentVariable(name), out int value) && value > 0 ? value : fallback;

static IResult ProfileText(ProfileState p) => Results.Text(p.ToText());
