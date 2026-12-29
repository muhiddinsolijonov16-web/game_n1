#nullable enable
/// <summary>
/// Raqib kutayotganlar navbati va davom etayotgan o'yinlar. Uzilgan o'yinchi token orqali o'z o'yiniga qaytadi.
/// </summary>
public sealed class Lobby(ILogger log, Db db)
{
    private readonly object _gate = new();
    private readonly List<Peer> _queue = new();
    private readonly Dictionary<string, (Room Room, int Slot)> _playing = new();

    /// <summary>
    /// Yangi ulanish. O'yini davom etayotgan bo'lsa unga qaytaradi, aks holda navbatga qo'yadi.
    /// resume = faqat eski o'yinga qaytmoqchi (yangi raqib kerak emas).
    /// </summary>
    public async Task Join(Peer peer, bool resume)
    {
        Room room;
        Peer opponent;
        lock (_gate)
        {
            if (_playing.TryGetValue(peer.Token, out var seat))
            {
                seat.Room.Rejoin(seat.Slot, peer);
                return;
            }
            if (!resume)
            {
                // bitta o'yinchi o'ziga raqib bo'lib qolmasin
                _queue.RemoveAll(p => p.Closed || p.Token == peer.Token);
                if (_queue.Count == 0)
                {
                    _queue.Add(peer);
                    return;
                }
                // eng uzoq kutgan birinchi o'ynaydi
                opponent = _queue[0];
                _queue.RemoveAt(0);
                room = new Room(opponent, peer, log, db);
                _playing[opponent.Token] = (room, 0);
                _playing[peer.Token] = (room, 1);
                _ = Task.Run(() => Play(room));
                return;
            }
        }
        await peer.Send([Room.NoMatchMessage]);
        await peer.Close();
    }

    /// <summary>Kutib turgan o'yinchi chiqib ketsa, navbatdan olinadi.</summary>
    public void Leave(Peer peer)
    {
        lock (_gate) _queue.Remove(peer);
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
