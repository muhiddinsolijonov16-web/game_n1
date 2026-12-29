using System.Net.WebSockets;

// Soxta o'yinchilar ulanadi va tasodifiy buyruqlar yuboradi.
// Ishlatish: dotnet run -- [manzil] [2 yoki 4]
int players = args.Length > 1 ? int.Parse(args[1]) : 2;
var url = new Uri((args.Length > 0 ? args[0] : "ws://localhost:5000/ws") + "?players=" + players);
await Task.WhenAll(Enumerable.Range(0, players).Select(i => Play(((char)('A' + i)).ToString())));

async Task Play(string name)
{
    using var socket = new ClientWebSocket();
    socket.Options.SetRequestHeader("X-Token", Guid.NewGuid().ToString("N"));
    await socket.ConnectAsync(url, CancellationToken.None);
    var buffer = new byte[65536];
    int snapshots = 0;
    while (true)
    {
        var result = await socket.ReceiveAsync(buffer.AsMemory(), CancellationToken.None);
        if (result.MessageType == WebSocketMessageType.Close) return;
        if (buffer[0] == 1) Console.WriteLine($"{name}: boshlandi, o'yinchi {buffer[1]} / {buffer[7]}");
        if (buffer[0] == 3)
        {
            Console.WriteLine($"{name}: tugadi, g'olib {(sbyte)buffer[1]}, {snapshots} ta holat keldi");
            return;
        }
        if (buffer[0] != 2 || ++snapshots % 10 != 0) continue;
        // buyruq: [1 = askar yuborish, qayerdan, qayerga]; noto'g'risini server rad etadi
        byte[] command = [1, (byte)Random.Shared.Next(12), (byte)Random.Shared.Next(12)];
        await socket.SendAsync(command.AsMemory(), WebSocketMessageType.Binary, true, CancellationToken.None);
    }
}
