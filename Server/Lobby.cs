#nullable enable
using Game.Core.Net;
/// <summary>
/// Raqib kutayotganlar navbati va davom etayotgan o'yinlar. Uzilgan o'yinchi token orqali o'z o'yiniga qaytadi.
/// </summary>
public sealed class Lobby
{
    private readonly ILogger log;
    private readonly Db db;
    private readonly object _gate = new();
    // har bir rejim (2 yoki 4 kishi) o'z navbatida kutadi
    private readonly Dictionary<int, List<Peer>> _queues = new() { [2] = new(), [4] = new() };
    private readonly List<Peer> _invites = new(); // do'stini kutayotganlar
    private readonly Dictionary<string, (Room Room, int Slot)> _playing = new();

    public Lobby(ILogger log, Db db)
    {
        this.log = log;
        this.db = db;
        _ = MatchLoop();
    }

    // qidiruv doirasi vaqt o'tishi bilan kengaygani uchun navbat har soniyada qayta tekshiriladi
    private async Task MatchLoop()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync())
        {
            try
            {
                lock (_gate)
                    foreach (int size in _queues.Keys.ToList()) MatchQueue(size);
            }
            catch (Exception e) { log.LogError(e, "Raqib tanlashda xato"); }
        }
    }

    // faqat _gate ichida chaqiriladi
    private void MatchQueue(int size)
    {
        var queue = _queues[size];
        queue.RemoveAll(p => p.Closed);
        while (true)
        {
            int[]? chosen = Matchmaker.Find(
                queue.Select(p => p.Rating).ToList(), queue.Select(p => p.Waiting.Elapsed.TotalSeconds).ToList(), size);
            if (chosen is null) return;
            var players = chosen.Select(i => queue[i]).ToArray();
            foreach (var player in players) queue.Remove(player);
            Start(players);
        }
    }

    /// <summary>
    /// Yangi ulanish. O'yini davom etayotgan bo'lsa unga qaytaradi, aks holda navbatga qo'yadi.
    /// resume = faqat eski o'yinga qaytmoqchi (yangi raqib kerak emas).
    /// </summary>
    public async Task Join(Peer peer, bool resume)
    {
        lock (_gate)
        {
            if (_playing.TryGetValue(peer.Token, out var seat))
            {
                if (resume)
                {
                    seat.Room.Rejoin(seat.Slot, peer);
                    return;
                }
                // yangi o'yin so'radi: eskisidan butunlay chiqadi
                seat.Room.Abandon(seat.Slot);
                _playing.Remove(peer.Token);
            }
            if (!resume)
            {
                // bitta o'yinchi o'ziga raqib bo'lib qolmasin, ikki joyda ham kutmasin
                foreach (var waiting in _queues.Values) waiting.RemoveAll(p => p.Closed || p.Token == peer.Token);
                _invites.RemoveAll(p => p.Closed || p.Token == peer.Token);
                if (peer.FriendId is long friend)
                {
                    // do'sti ham aynan shu o'yinchini kutayotgan bo'lsa, o'yin boshlanadi
                    var opponent = _invites.Find(p => p.Profile!.Id == friend && p.FriendId == peer.Profile!.Id);
                    if (opponent is null)
                    {
                        _invites.Add(peer);
                        return;
                    }
                    _invites.Remove(opponent);
                    Start([opponent, peer]);
                    return;
                }

                _queues[peer.Players].Add(peer);
                MatchQueue(peer.Players);
                return;
            }
        }
        await peer.Send([Room.NoMatchMessage]);
        await peer.Close();
    }

    // faqat _gate ichida chaqiriladi
    private void Start(Peer[] players)
    {
        var room = new Room(players, log, db);
        for (int i = 0; i < players.Length; i++) _playing[players[i].Token] = (room, i);
        _ = Task.Run(() => Play(room));
    }

    /// <summary>Kutib turgan o'yinchi chiqib ketsa, navbatdan olinadi.</summary>
    public void Leave(Peer peer)
    {
        lock (_gate)
        {
            foreach (var queue in _queues.Values) queue.Remove(peer);
            _invites.Remove(peer);
        }
    }

    /// <summary>Shu o'yinchini o'yinga chaqirib turganlar.</summary>
    public HashSet<long> Inviting(long id)
    {
        lock (_gate) return _invites.Where(p => !p.Closed && p.FriendId == id).Select(p => p.Profile!.Id).ToHashSet();
    }

    private async Task Play(Room room)
    {
        try { await room.Run(); }
        catch (Exception e) { log.LogError(e, "O'yin xato bilan to'xtadi"); }
        finally
        {
            lock (_gate)
                foreach (var key in _playing.Where(p => p.Value.Room == room).Select(p => p.Key).ToList())
                    _playing.Remove(key);
            await room.RejectLate();
        }
    }
}
