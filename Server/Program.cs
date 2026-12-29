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
    return ProfileText(profile with { Name = name });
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
    Profile profile = null;
    if (db is not null && token is not null)
    {
        try { profile = await db.GetOrCreate(token); }
        catch (Exception e) { app.Logger.LogError(e, "Profil o'qilmadi"); }
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var peer = new Peer(socket, token ?? Guid.NewGuid().ToString("N"), profile);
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

static IResult ProfileText(Profile p) => Results.Text($"{p.Id}\n{p.Name}\n{p.Games}\n{p.Wins}");
