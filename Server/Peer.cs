using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading.Channels;
using Game.Core;
using Game.Core.Net;

/// <summary>Bitta ulangan o'yinchi.</summary>
public sealed class Peer
{
    private readonly WebSocket socket;
    // har bir o'yinchining o'z yuborish navbati: sekin internet o'yin siklini to'xtatmaydi
    private readonly Channel<byte[]> _outbox = Channel.CreateBounded<byte[]>(64);
    private readonly Task _pump;

    public Peer(WebSocket socket, string token, ProfileState profile)
    {
        this.socket = socket;
        Token = token;
        Profile = profile;
        _pump = Pump();
    }

    // mijozdan keladigan "o'yinni tark etdim" xabari (1 bayt)
    private const byte LeaveMessage = 9;
    // bir soniyada bundan ko'p xabar yuborgan mijoz uziladi
    private const int MaxMessagesPerSecond = 40;

    /// <summary>Qidirayotgan o'yini necha kishilik (2 yoki 4).</summary>
    public int Players { get; init; } = 2;

    /// <summary>Qurilmani tanish uchun (qayta ulanishda). Bu hali hisob emas.</summary>
    public string Token { get; }
    public volatile bool Left;

    /// <summary>Do'st bilan o'ynamoqchi bo'lsa, uning ID si; tasodifiy raqib uchun null.</summary>
    public long? FriendId { get; init; }

    /// <summary>Bazadagi o'yinchi; mehmon yoki baza yo'q bo'lsa null.</summary>
    public ProfileState Profile { get; }
    /// <summary>Raqib tanlashda ishlatiladigan reyting.</summary>
    public int Rating => Profile?.Rating ?? Economy.StartRating;

    /// <summary>Navbatda qancha kutayotgani.</summary>
    public System.Diagnostics.Stopwatch Waiting { get; } = System.Diagnostics.Stopwatch.StartNew();
    public ConcurrentQueue<NetCommand> Commands { get; } = new();
    public volatile bool Closed;

    /// <summary>Buyruqlarni o'qiydi. Noto'g'ri xabar tashlab yuboriladi.</summary>
    public async Task ReceiveLoop(CancellationToken token)
    {
        var buffer = new byte[64];
        var window = System.Diagnostics.Stopwatch.StartNew();
        int received = 0;
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer.AsMemory(), token);
                if (result.MessageType == WebSocketMessageType.Close) break;
                // juda katta xabar yuborgan mijoz uziladi
                if (!result.EndOfMessage) break;
                if (window.ElapsedMilliseconds >= 1000)
                {
                    window.Restart();
                    received = 0;
                }
                if (++received > MaxMessagesPerSecond) break;
                if (result.Count == 1 && buffer[0] == LeaveMessage) { Left = true; break; }
                // navbat cheklangan: buyruq yog'dirib serverni to'ldirib bo'lmaydi
                if (NetCommand.TryDecode(buffer[..result.Count], out var command) && Commands.Count < 16)
                    Commands.Enqueue(command);
            }
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException) { }
        finally
        {
            Closed = true;
            _outbox.Writer.TryComplete();
            await _pump; // soket yuborish tugamasdan yo'q qilinmasin
        }
    }

    /// <summary>Xabarni navbatga qo'yadi va kutmaydi. Navbati to'lgan mijoz uziladi.</summary>
    public Task Send(byte[] data)
    {
        if (!Closed && !_outbox.Writer.TryWrite(data) && !_outbox.Reader.Completion.IsCompleted
            && _outbox.Reader.Count >= 64)
        {
            Closed = true;
            socket.Abort();
        }
        return Task.CompletedTask;
    }

    /// <summary>Navbatdagi xabarlar yuborilgach ulanishni yopadi.</summary>
    public async Task Close()
    {
        _outbox.Writer.TryComplete();
        // juda sekin mijoz uchun cheksiz kutilmaydi
        if (await Task.WhenAny(_pump, Task.Delay(TimeSpan.FromSeconds(4))) != _pump) socket.Abort();
    }

    // navbatni bittalab yuboradi (soketda bir vaqtda faqat bitta yuborish bo'ladi)
    private async Task Pump()
    {
        try
        {
            await foreach (var data in _outbox.Reader.ReadAllAsync())
            {
                if (Closed) return;
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                await socket.SendAsync(data.AsMemory(), WebSocketMessageType.Binary, true, timeout.Token);
            }
            if (Closed) return;
            using var closing = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "tugadi", closing.Token);
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException or ObjectDisposedException
            or InvalidOperationException or IOException)
        {
            Closed = true;
        }
    }
}
