using System.Buffers.Binary;
using System.Collections.Concurrent;
using Game.Core;
using Game.Core.Net;

/// <summary>Bitta online o'yin (2 yoki 4 o'yinchi, hamma o'zi uchun). Holatga faqat shu sikl tegadi.</summary>
public sealed class Room(Peer[] peers, ILogger log, Db db)
{
    // serverdan keladigan xabar turlari (birinchi bayt)
    private const byte StartMessage = 1, SnapshotMessage = 2, EndMessage = 3, OpponentMessage = 4;
    private const byte OpponentNameMessage = 6, RewardMessage = 7;
    public const byte NoMatchMessage = 5;

    // uzilgan o'yinchi shuncha soniya ichida qaytmasa, o'yindan chiqadi
    private const double ReconnectSeconds = 15;

    private readonly ConcurrentQueue<(int Slot, Peer Peer)> _rejoins = new();
    private readonly ConcurrentQueue<int> _abandoned = new();
    private readonly double?[] _lostAt = new double?[peers.Length];
    private readonly bool[] _gone = new bool[peers.Length]; // butunlay chiqib ketgan
    private readonly Peer[] _peers = [.. peers];

    /// <summary>Qayta ulangan o'yinchini navbatga qo'yadi; o'yin sikli qabul qiladi.</summary>
    public void Rejoin(int slot, Peer peer) => _rejoins.Enqueue((slot, peer));

    /// <summary>O'yinchi bu o'yinni tashlab, yangisini qidirmoqda.</summary>
    public void Abandon(int slot) => _abandoned.Enqueue(slot);

    /// <summary>O'yin tugagach kelib qolganlarga o'yin yo'qligini aytadi.</summary>
    public async Task RejectLate()
    {
        while (_rejoins.TryDequeue(out var late)) await Reject(late.Peer);
    }

    private static async Task Reject(Peer peer)
    {
        await peer.Send([NoMatchMessage]);
        await peer.Close();
    }

    private async Task SendStart(int slot, int seed, int territories)
    {
        // [1, sizning raqamingiz, seed (4 bayt), hududlar soni, o'yinchilar soni]
        var start = new byte[8];
        start[0] = StartMessage;
        start[1] = (byte)slot;
        BinaryPrimitives.WriteInt32LittleEndian(start.AsSpan(2), seed);
        start[6] = (byte)territories;
        start[7] = (byte)_peers.Length;
        await _peers[slot].Send(start);

        // [6, raqib raqami, ismi]
        for (int i = 0; i < _peers.Length; i++)
        {
            string name = _peers[i].Profile?.Name;
            if (i != slot && name is not null)
                await _peers[slot].Send([OpponentNameMessage, (byte)i, .. System.Text.Encoding.UTF8.GetBytes(name)]);
        }
    }

    private async Task SaveResult(int[] places, int winner, float seconds)
    {
        // hammasi hisobli bo'lsagina statistika yoziladi
        if (db is null || _peers.Any(p => p.Profile is null)) return;
        try
        {
            var changes = await db.SaveResult(_peers.Select(p => p.Profile.Id).ToArray(), places, winner,
                seconds >= Economy.MinRewardSeconds);
            // [7, olingan tanga, reyting o'zgarishi]: natija oynasida ko'rsatiladi
            for (int i = 0; i < _peers.Length; i++)
                await _peers[i].Send([RewardMessage, (byte)changes[i].Coins, unchecked((byte)(sbyte)changes[i].Rating)]);
        }
        catch (Exception e) { log.LogError(e, "Natija saqlanmadi"); }
    }

    private async Task AcceptRejoins(int seed, int territories)
    {
        while (_rejoins.TryDequeue(out var back))
        {
            if (_gone[back.Slot])
            {
                await Reject(back.Peer);
                continue;
            }
            Peer old = _peers[back.Slot];
            _peers[back.Slot] = back.Peer;
            _lostAt[back.Slot] = null;
            _ = old.Close(); // o'yin sikli kutmaydi
            await SendStart(back.Slot, seed, territories);
            await SendOthers(back.Slot, [OpponentMessage, 1]);
        }
    }

    /// <summary>
    /// Uzilgan va chiqib ketganlarni o'yindan chiqaradi.
    /// Qolgan hamma bir vaqtda uzilgan bo'lsa true (durang).
    /// </summary>
    private async Task<bool> CheckConnections(OnlineMatch match, double now)
    {
        var leaving = new List<int>();
        while (_abandoned.TryDequeue(out int slot))
            if (!_gone[slot]) leaving.Add(slot);

        bool anyExplicit = leaving.Count > 0;
        for (int i = 0; i < _peers.Length; i++)
        {
            if (_gone[i] || !_peers[i].Closed || leaving.Contains(i)) continue;
            if (_peers[i].Left)
            {
                leaving.Add(i);
                anyExplicit = true;
                continue;
            }
            if (_lostAt[i] is null)
            {
                _lostAt[i] = now;
                await SendOthers(i, [OpponentMessage, 0]);
            }
            else if (now - _lostAt[i] > ReconnectSeconds) leaving.Add(i);
        }
        if (leaving.Count == 0) return false;

        // o'zi chiqmagan, lekin qolgan hamma uzilgan: g'olib yo'q
        if (!anyExplicit && _gone.Count(g => !g) == leaving.Count && leaving.Count > 1) return true;

        foreach (int slot in leaving)
        {
            _gone[slot] = true;
            match.Forfeit(slot);
            _ = _peers[slot].Close();
        }
        return false;
    }

    // baza yo'q bo'lsa (sinov) qurollar ochiq; baza bor, hisob yo'q bo'lsa yopiq
    private Loadout LoadoutFor(Peer peer) =>
        new(peer.Profile?.Levels, allOpen: db is null);

    /// <summary>Xarita yaratadi, o'yinni yuritadi va natijani yuboradi.</summary>
    public async Task Run()
    {
        int seed = Random.Shared.Next(1, int.MaxValue);
        // 4 kishida har kimga joy yetishi uchun hudud ko'proq
        int territories = _peers.Length == OnlineSetup.Duel ? Random.Shared.Next(8, 13) : 12;
        var config = OnlineSetup.Config();
        var state = OnlineSetup.Build(config, seed, territories, _peers.Length, out _);
        var match = new OnlineMatch(config, state, new OnlineWeaponRules(), [.. _peers.Select(LoadoutFor)]);

        for (int i = 0; i < _peers.Length; i++) await SendStart(i, seed, territories);
        log.LogInformation("O'yin boshlandi: seed {Seed}, {Players} o'yinchi", seed, _peers.Length);

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        double last = 0;
        int frame = 0;
        bool allLost = false;
        while (!match.Simulation.IsOver && !allLost)
        {
            await timer.WaitForNextTickAsync();
            await AcceptRejoins(seed, territories);
            for (int i = 0; i < _peers.Length; i++)
                while (_peers[i].Commands.TryDequeue(out var command))
                    if (!_gone[i]) match.Execute(i, command);

            double now = clock.Elapsed.TotalSeconds;
            match.Tick((float)(now - last));
            last = now;

            allLost = await CheckConnections(match, now);

            // holat soniyasiga 10 marta yuboriladi
            if (++frame % 2 == 0) await Broadcast(Snapshot(match));
        }

        int winner = allLost ? -1 : GameRules.FindWinner(match.Simulation.State);
        int[] places = allLost ? new int[_peers.Length] : match.Places();
        // mijoz profilni so'raganda yangi bo'lishi uchun oldin saqlanadi
        await SaveResult(places, winner, (float)clock.Elapsed.TotalSeconds);
        await Broadcast(Snapshot(match));
        await Broadcast([EndMessage, unchecked((byte)(sbyte)winner)]);
        await Task.WhenAll(_peers.Select(p => p.Close()));
        log.LogInformation("O'yin tugadi: g'olib {Winner}", winner);
    }

    private static byte[] Snapshot(OnlineMatch match) => [SnapshotMessage, .. match.WriteSnapshot()];

    private Task Broadcast(byte[] data) => Task.WhenAll(_peers.Select(p => p.Send(data)));

    private Task SendOthers(int slot, byte[] data) =>
        Task.WhenAll(_peers.Where((_, i) => i != slot).Select(p => p.Send(data)));
}
