using System.Buffers.Binary;
using Game.Core;
using Game.Core.Net;

/// <summary>Bitta 1v1 o'yin. Holatga faqat shu sikl tegadi.</summary>
public sealed class Room(Peer first, Peer second, ILogger log)
{
    // serverdan keladigan xabar turlari (birinchi bayt)
    private const byte StartMessage = 1, SnapshotMessage = 2, EndMessage = 3;

    private readonly Peer[] _peers = [first, second];

    /// <summary>Xarita yaratadi, o'yinni yuritadi va natijani yuboradi.</summary>
    public async Task Run()
    {
        int seed = Random.Shared.Next(1, int.MaxValue);
        int territories = Random.Shared.Next(8, 13);
        // Unity'dagi Main sahnasi sozlamalari bilan bir xil
        var config = new GameConfig { SoldierSpeed = 1.2f, SendGapDistance = 1.02f };
        var map = MapGenerator.Generate(seed, new MapGenConfig { ForcedTerritoryCount = territories, PlayerCount = 2 });
        var state = MapStateBuilder.Build(map, config);
        // MapStateBuilder 2-o'yinchini bot qiladi; online'da ikkalasi ham odam
        state.Players[1] = new Player(1, false);
        var match = new OnlineMatch(config, state, new OnlineWeaponRules());

        for (int i = 0; i < 2; i++)
        {
            var start = new byte[7];
            start[0] = StartMessage;
            start[1] = (byte)i;
            BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(2), seed);
            start[6] = (byte)territories;
            await _peers[i].Send(start);
        }
        log.LogInformation("O'yin boshlandi: seed {Seed}", seed);

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double last = 0;
        int frame = 0;
        while (!match.Simulation.IsOver && !_peers[0].Closed && !_peers[1].Closed)
        {
            await timer.WaitForNextTickAsync();
            for (int i = 0; i < 2; i++)
                while (_peers[i].Commands.TryDequeue(out var command))
                    match.Execute(i, command);

            double now = clock.Elapsed.TotalSeconds;
            match.Tick((float)(now - last));
            last = now;

            // holat soniyasiga 10 marta yuboriladi
            if (++frame % 2 == 0) await Broadcast(Snapshot(match));
        }

        // kimdir uzilsa, qolgan o'yinchi g'olib
        int winner = _peers[0].Closed ? (_peers[1].Closed ? -1 : 1)
            : _peers[1].Closed ? 0
            : match.Simulation.WinnerId;
        await Broadcast(Snapshot(match));
        await Broadcast([EndMessage, unchecked((byte)(sbyte)winner)]);
        foreach (var peer in _peers) await peer.Close();
        log.LogInformation("O'yin tugadi: g'olib {Winner}", winner);
    }

    private static byte[] Snapshot(OnlineMatch match) => [SnapshotMessage, .. match.WriteSnapshot()];

    private Task Broadcast(byte[] data) => Task.WhenAll(_peers[0].Send(data), _peers[1].Send(data));
}
