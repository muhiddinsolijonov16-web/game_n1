using System.Net.WebSockets;

// Ikkita soxta o'yinchi ulanadi va tasodifiy buyruqlar yuboradi.
var url = new Uri(args.Length > 0 ? args[0] : "ws://localhost:5000/ws");
await Task.WhenAll(Play("A"), Play("B"));

async Task Play(string name)
{
    using var socket = new ClientWebSocket();
    await socket.ConnectAsync(url, CancellationToken.None);
    var buffer = new byte[65536];
    int snapshots = 0;
    while (true)
    {
        var result = await socket.ReceiveAsync(buffer.AsMemory(), CancellationToken.None);
        if (result.MessageType == WebSocketMessageType.Close) return;
        if (buffer[0] == 1) Console.WriteLine($"{name}: boshlandi, o'yinchi {buffer[1]}");
        if (buffer[0] == 3)
        {
            Console.WriteLine($"{name}: tugadi, g'olib {(sbyte)buffer[1]}, {snapshots} ta holat keldi");
            return;
        }
        if (buffer[0] != 2 || ++snapshots % 10 != 0) continue;
        // buyruq: [1 = askar yuborish, qayerdan, qayerga]; noto'g'risini server rad etadi
        byte[] command = [1, (byte)Random.Shared.Next(8), (byte)Random.Shared.Next(8)];
        await socket.SendAsync(command.AsMemory(), WebSocketMessageType.Binary, true, CancellationToken.None);
    }
}
