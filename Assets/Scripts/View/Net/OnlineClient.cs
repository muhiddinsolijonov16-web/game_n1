using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Game.View
{
    /// <summary>
    /// Server bilan WebSocket ulanishi. Unity'ga bog'liq emas: xabarlar navbatga yig'iladi,
    /// asosiy oqim ularni TryRead bilan oladi.
    /// </summary>
    public sealed class OnlineClient : IDisposable
    {
        private readonly ClientWebSocket socket = new ClientWebSocket();
        private readonly CancellationTokenSource cancel = new CancellationTokenSource();
        private readonly ConcurrentQueue<byte[]> inbox = new ConcurrentQueue<byte[]>();
        private readonly SemaphoreSlim sendLock = new SemaphoreSlim(1, 1);
        private volatile bool closed;
        private volatile bool connected;

        public bool Connected { get { return connected; } }

        /// <summary>Ulanish yopilgan yoki ulanib bo'lmagan.</summary>
        public bool Closed { get { return closed; } }

        public OnlineClient(string url, string token = null)
        {
            if (token != null) socket.Options.SetRequestHeader("X-Token", token);
            Task.Run(() => Run(url));
        }

        public bool TryRead(out byte[] message)
        {
            return inbox.TryDequeue(out message);
        }

        public async void Send(byte[] data)
        {
            if (!connected || closed) return;
            try
            {
                await sendLock.WaitAsync(cancel.Token);
                try
                {
                    await socket.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Binary, true, cancel.Token);
                }
                finally { sendLock.Release(); }
            }
            catch (Exception) { closed = true; }
        }

        /// <summary>Serverga "tark etdim" deb aytib, ulanishni yopadi.</summary>
        public async void Leave()
        {
            Send(new byte[] { 9 });
            await Task.Delay(500);
            Dispose();
        }

        private async Task Run(string url)
        {
            try
            {
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(8));
                    await socket.ConnectAsync(new Uri(url), timeout.Token);
                }

                connected = true;
                var buffer = new byte[8192];
                var message = new MemoryStream();
                while (socket.State == WebSocketState.Open)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancel.Token);
                    if (result.MessageType == WebSocketMessageType.Close) break;

                    // katta holat bir necha bo'lakda kelishi mumkin
                    message.Write(buffer, 0, result.Count);
                    // haddan tashqari katta xabar (soxta server): ulanish uziladi
                    if (message.Length > 65536) break;
                    if (!result.EndOfMessage) continue;
                    inbox.Enqueue(message.ToArray());
                    message.SetLength(0);
                }
            }
            catch (Exception) { }
            finally
            {
                closed = true;
                socket.Dispose();
            }
        }

        public void Dispose()
        {
            closed = true;
            cancel.Cancel();
        }
    }
}
