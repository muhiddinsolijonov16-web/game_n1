using System.Buffers.Binary;
using System.Collections.Concurrent;
using Game.Core;
using Game.Core.Net;

/// <summary>Bitta 1v1 o'yin. Holatga faqat shu sikl tegadi.</summary>
public sealed class Room(Peer first, Peer second, ILogger log, Db db)
{
    // serverdan keladigan xabar turlari (birinchi bayt)
    private const byte StartMessage = 1, SnapshotMessage = 2, EndMessage = 3, OpponentMessage = 4;
    private const byte OpponentNameMessage = 6, RewardMessage = 7;
    public const byte NoMatchMessage = 5;

    // uzilgan o'yinchi shuncha soniya ichida qaytmasa, yutqazadi
    private const double ReconnectSeconds = 15;

    private readonly ConcurrentQueue<(int Slot, Peer Peer)> _rejoins = new();
    private readonly double?[] _lostAt = new double?[2];

    private readonly Peer[] _peers = [first, second];

    /// <summary>Qayta ulangan o'yinchini navbatga qo'yadi; o'yin sikli qabul qiladi.</summary>
    public void Rejoin(int slot, Peer peer) => _rejoins.Enqueue((slot, peer));

    /// <summary>O'yin tugagach kelib qolganlarga o'yin yo'qligini aytadi.</summary>
    public async Task RejectLate()
    {
        while (_rejoins.TryDequeue(out var late))
        {
            await late.Peer.Send([NoMatchMessage]);
            await late.Peer.Close();
        }
    }

    private async Task SendStart(int slot, int seed, int territories)
    {
        var start = new byte[7];
        start[0] = StartMessage;
        start[1] = (byte)slot;
        BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(2), seed);
        start[6] = (byte)territories;
        await _peers[slot].Send(start);

        string name = _peers[1 - slot].Profile?.Name;
        if (name is not null) await _peers[slot].Send([OpponentNameMessage, .. System.Text.Encoding.UTF8.GetBytes(name)]);
    }

    private async Task SaveResult(int winner)
    {
        ProfileState a = _peers[0].Profile, b = _peers[1].Profile;
        // ikkalasi ham hisobli bo'lsagina statistika yoziladi
        if (db is null || a is null || b is null) return;
        try
        {
            var changes = await db.SaveResult(a.Id, b.Id, winner < 0 ? null : _peers[winner].Profile.Id);
            // [7, olingan tanga, reyting o'zgarishi]: natija oynasida ko'rsatiladi
            foreach (var peer in _peers)
                if (changes.TryGetValue(peer.Profile.Id, out var change))
                    await peer.Send([RewardMessage, (byte)change.Coins, unchecked((byte)(sbyte)change.Rating)]);
        }
        catch (Exception e) { log.LogError(e, "Natija saqlanmadi"); }
    }

    /// <summary>Uzilganlarni belgilaydi. O'yin tugashi kerak bo'lsa g'olibni qaytaradi (-1 durang), aks holda null.</summary>
    private async Task<int?> CheckConnections(double now)
    {
        for (int i = 0; i < 2; i++)
        {
            if (!_peers[i].Closed) continue;
            if (_peers[i].Left) return 1 - i; // o'zi chiqib ketgan: kutilmaydi
            if (_lostAt[i] is null)
            {
                _lostAt[i] = now;
                await _peers[1 - i].Send([OpponentMessage, 0]);
            }
        }

        bool first = now - _lostAt[0] > ReconnectSeconds, second = now - _lostAt[1] > ReconnectSeconds;
        if (first && second) return -1;
        if (first) return 1;
        if (second) return 0;
        return null;
    }

    // baza yo'q bo'lsa (sinov) qurollar ochiq; baza bor, hisob yo'q bo'lsa yopiq
    private Loadout LoadoutFor(Peer peer) =>
        new(peer.Profile?.Levels, allOpen: db is null);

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
        var match = new OnlineMatch(config, state, new OnlineWeaponRules(),
            [LoadoutFor(_peers[0]), LoadoutFor(_peers[1])]);

        for (int i = 0; i < 2; i++) await SendStart(i, seed, territories);
        log.LogInformation("O'yin boshlandi: seed {Seed}", seed);

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double last = 0;
        int frame = 0;
        int? forfeit = null;
        while (!match.Simulation.IsOver && forfeit is null)
        {
            await timer.WaitForNextTickAsync();
            while (_rejoins.TryDequeue(out var back))
            {
                Peer old = _peers[back.Slot];
                _peers[back.Slot] = back.Peer;
                _lostAt[back.Slot] = null;
                await old.Close();
                await SendStart(back.Slot, seed, territories);
                await _peers[1 - back.Slot].Send([OpponentMessage, 1]);
            }
            for (int i = 0; i < 2; i++)
                while (_peers[i].Commands.TryDequeue(out var command))
                    match.Execute(i, command);

            double now = clock.Elapsed.TotalSeconds;
            match.Tick((float)(now - last));
            last = now;

            forfeit = await CheckConnections(now);

            // holat soniyasiga 10 marta yuboriladi
            if (++frame % 2 == 0) await Broadcast(Snapshot(match));
        }

        int winner = forfeit ?? match.Simulation.WinnerId;
        await SaveResult(winner); // mijoz profilni so'raganda yangi bo'lishi uchun oldin saqlanadi
        await Broadcast(Snapshot(match));
        await Broadcast([EndMessage, unchecked((byte)(sbyte)winner)]);
        foreach (var peer in _peers) await peer.Close();
        log.LogInformation("O'yin tugadi: g'olib {Winner}", winner);
    }

    private static byte[] Snapshot(OnlineMatch match) => [SnapshotMessage, .. match.WriteSnapshot()];

    private Task Broadcast(byte[] data) => Task.WhenAll(_peers[0].Send(data), _peers[1].Send(data));
}
