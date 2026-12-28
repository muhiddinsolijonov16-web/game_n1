#nullable enable
/// <summary>Kutayotgan o'yinchilarni juftlaydi.</summary>
public sealed class Lobby(ILogger log)
{
    private readonly object _gate = new();
    private Peer? _waiting;

    /// <summary>Yangi o'yinchi: raqib bo'lsa o'yin boshlanadi, bo'lmasa kutadi.</summary>
    public void Join(Peer peer)
    {
        Peer opponent;
        lock (_gate)
        {
            if (_waiting is null || _waiting.Closed)
            {
                _waiting = peer;
                return;
            }
            opponent = _waiting;
            _waiting = null;
        }
        _ = Task.Run(async () =>
        {
            try { await new Room(opponent, peer, log).Run(); }
            catch (Exception e) { log.LogError(e, "O'yin xato bilan to'xtadi"); }
        });
    }

    /// <summary>Kutib turgan o'yinchi chiqib ketsa, navbatdan olinadi.</summary>
    public void Leave(Peer peer)
    {
        lock (_gate)
            if (_waiting == peer) _waiting = null;
    }
}
