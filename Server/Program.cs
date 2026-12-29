using Game.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://0.0.0.0:5000");
var app = builder.Build();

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

app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(5), KeepAliveTimeout = TimeSpan.FromSeconds(10) });
app.MapGet("/", () => "Server ishlayapti");

app.MapGet("/me", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    return ProfileText(await db.GetOrCreate(token));
});

app.MapPost("/me/name", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();

    string name = request.Query["name"].ToString().Trim();
    if (name.Length is < 3 or > 16 || !name.All(c => char.IsLetterOrDigit(c) || c is ' ' or '_' or '\'' or '’'))
        return Results.BadRequest();

    var profile = await db.GetOrCreate(token);
    await db.Rename(profile.Id, name);
    profile.Name = name;
    return ProfileText(profile);
});

app.MapGet("/leaderboard", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    var profile = await db.GetOrCreate(token);
    return Results.Text(await db.Leaderboard(profile.Id));
});

// qatorlar: tur (i = chaqiryapti, r = so'rov, f = do'st), id, ism, reyting
app.MapGet("/friends", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    var profile = await db.GetOrCreate(token);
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

    var profile = await db.GetOrCreate(token);
    if (other == profile.Id) return Results.BadRequest();
    if (action == "add") return await db.AddFriend(profile.Id, other) ? Results.Ok() : Results.NotFound();
    if (action != "remove") return Results.NotFound();
    await db.RemoveFriend(profile.Id, other);
    return Results.Ok();
});

// offline level yutildi. Olmos beradigan endpoint ataylab yo'q: olmos faqat pulga
app.MapPost("/me/reward", async (HttpRequest request) =>
{
    if (db is null) return Results.StatusCode(503);
    string token = TokenOf(request);
    if (token is null) return Results.Unauthorized();
    if (!int.TryParse(request.Query["level"], out int level) || level < 1 || level > LevelCatalog.LevelCount
        || !long.TryParse(request.Query["seq"], out long seq) || seq < 1)
        return Results.BadRequest();

    var profile = await db.GetOrCreate(token);
    bool added = await db.ClaimReward(profile.Id, Economy.LevelReward(level), seq);
    profile = await db.GetOrCreate(token);
    // seq eski bo'lsa, bu mukofot avval qo'shilgan
    return added || seq <= profile.LastClaim ? ProfileText(profile) : Results.StatusCode(429);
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

    var profile = await db.GetOrCreate(token);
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

    var profile = await db.GetOrCreate(token);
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
    // tokensiz ulanish (TestClient) mehmon: bazaga yozilmaydi
    string token = TokenOf(context.Request);
    ProfileState profile = null;
    if (db is not null && token is not null)
    {
        try { profile = await db.GetOrCreate(token); }
        catch (Exception e) { app.Logger.LogError(e, "Profil o'qilmadi"); }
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

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var peer = new Peer(socket, token ?? Guid.NewGuid().ToString("N"), profile) { FriendId = friend };
    await lobby.Join(peer, context.Request.Query["resume"] == "1");
    await peer.ReceiveLoop(context.RequestAborted);
    lobby.Leave(peer);
});
app.Run();

// token sarlavhada keladi, chunki manzil (URL) server logiga yoziladi
static string TokenOf(HttpRequest request)
{
    string token = request.Headers["X-Token"].ToString();
    return token.Length is >= 32 and <= 64 ? token : null;
}

static IResult ProfileText(ProfileState p) => Results.Text(p.ToText());
