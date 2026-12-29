var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["urls"] ?? "http://0.0.0.0:5000");
var app = builder.Build();
var lobby = new Lobby(app.Logger);

app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(5), KeepAliveTimeout = TimeSpan.FromSeconds(10) });
app.MapGet("/", () => "Server ishlayapti");
app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    string token = context.Request.Query["token"].ToString();
    if (token.Length is 0 or > 64) token = Guid.NewGuid().ToString("N");
    var peer = new Peer(socket, token);
    await lobby.Join(peer, context.Request.Query["resume"] == "1");
    await peer.ReceiveLoop(context.RequestAborted);
    lobby.Leave(peer);
});
app.Run();
