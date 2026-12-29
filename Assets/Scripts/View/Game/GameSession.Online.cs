using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Net;
using UnityEngine;

namespace Game.View
{
    // GameSession'ning online qismi: o'yin serverda yuradi, telefon faqat buyruq yuboradi va holatni chizadi.
    public sealed partial class GameSession
    {
        public enum OnlineState { Off, Searching, Playing, Finished, Failed }

        // Telefonda sinash uchun localhost o'rniga noutbuk IP manzili yoziladi: ws://192.168.x.x:5000/ws
        public const string ServerUrl = "ws://localhost:5000/ws";
        private const float SilenceLimit = 4f;   // shuncha soniya holat kelmasa, aloqa uzilgan
        private const float ReconnectLimit = 14f; // server 15 soniya kutadi
        private const float SearchLimit = 60f;

        private OnlineClient client;
        private OnlineMatch onlineMatch;
        private float lastSnapshotTime;
        private int onlineWinner = GameRules.NoWinner;
        private float searchStarted;
        private long invitedFriend;
        private float reconnectStarted;
        private float nextAttempt;
        private readonly HashSet<int> seenStrikes = new HashSet<int>();

        public OnlineState Online { get; private set; }

        /// <summary>Tugagan online o'yinda olingan tanga va reyting o'zgarishi (server yuboradi).</summary>
        public int OnlineCoins { get; private set; }
        public int OnlineRatingChange { get; private set; }

        /// <summary>Raqibning ismi; server yubormasa "Raqib".</summary>
        public string OpponentName { get; private set; }

        /// <summary>O'yin paytida aloqa uzilgan, qayta ulanishga urinilmoqda.</summary>
        public bool Reconnecting { get; private set; }

        /// <summary>Failed holatining sababi, ekranda ko'rsatiladi.</summary>
        public string OnlineError { get; private set; }

        /// <summary>Raqib qidirishga ketgan soniyalar.</summary>
        public int SearchSeconds { get { return (int)(Time.unscaledTime - searchStarted); } }

        // Qurilmaning tasodifiy belgisi: server uzilgan o'yinchini shu orqali taniydi
        public static string Token
        {
            get
            {
                string token = PlayerPrefs.GetString("player_token", string.Empty);
                if (token.Length == 0)
                {
                    token = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString("player_token", token);
                    PlayerPrefs.Save();
                }
                return token;
            }
        }

        private static OnlineClient Connect(bool resume, long friendId = 0)
        {
            string query = resume ? "?resume=1" : friendId > 0 ? "?friend=" + friendId : string.Empty;
            return new OnlineClient(ServerUrl + query, Token);
        }

        /// <summary>Hozir online o'yin ekranda (ketayotgan yoki tugagan).</summary>
        public bool IsOnlineMatch { get { return onlineMatch != null; } }

        /// <summary>Raqib qidiradi; friendId berilsa, faqat shu do'stni kutadi.</summary>
        public void SearchOnline(long friendId = 0)
        {
            LeaveOnline();
            client = Connect(false, friendId);
            invitedFriend = friendId;
            searchStarted = Time.unscaledTime;
            Online = OnlineState.Searching;
            Application.runInBackground = true;
        }

        /// <summary>Ulanishni uzadi va offline holatiga qaytaradi.</summary>
        public void LeaveOnline()
        {
            // o'yinni o'zi tark etsa, server 15 soniya kutib o'tirmaydi
            if (client != null && Online == OnlineState.Playing) client.Leave();
            client = Online == OnlineState.Playing ? null : client;
            CloseClient();
            Reconnecting = false;
            Online = OnlineState.Off;
            if (onlineMatch != null) StartLevel(level);
        }

        private void CloseClient()
        {
            if (client != null) client.Dispose();
            client = null;
        }

        /// <summary>Server xabarlarini o'qiydi. Har kadrda chaqiriladi.</summary>
        private void PollOnline()
        {
            if (client == null) return;

            byte[] data;
            while (client != null && client.TryRead(out data))
            {
                if (data.Length == 7 && data[0] == 1) BeginOnline(data[1], BitConverter.ToInt32(data, 2), data[6]);
                else if (data.Length > 1 && data[0] == 2) ApplyOnlineSnapshot(data);
                else if (data.Length == 3 && data[0] == 7)
                {
                    OnlineCoins = data[1];
                    OnlineRatingChange = (sbyte)data[2];
                }
                else if (data.Length == 2 && data[0] == 3) FinishOnline((sbyte)data[1]);
                else if (data.Length == 2 && data[0] == 4)
                    ShowToast(data[1] == 0 ? "Raqib uzildi, kutilmoqda..." : "Raqib qaytdi");
                else if (data.Length > 1 && data[0] == 6)
                    OpponentName = System.Text.Encoding.UTF8.GetString(data, 1, data.Length - 1);
                else if (data.Length == 1 && data[0] == 5) FailOnline("O'yin allaqachon tugagan");
            }

            if (Online == OnlineState.Searching)
            {
                if (client.Closed) FailOnline("Serverga ulanib bo'lmadi");
                else if (Time.unscaledTime - searchStarted > SearchLimit) FailOnline(invitedFriend > 0 ? "Do'stingiz javob bermadi" : "Raqib topilmadi");
            }
            else if (Online == OnlineState.Playing)
            {
                CheckConnection();
            }
        }

        private void CheckConnection()
        {
            float now = Time.unscaledTime;
            if (!Reconnecting)
            {
                if (client != null && !client.Closed && now - lastSnapshotTime <= SilenceLimit) return;
                Reconnecting = true;
                reconnectStarted = now;
                nextAttempt = now;
                CloseClient();
            }

            if (now - reconnectStarted > ReconnectLimit)
            {
                FailOnline("Aloqa uzildi");
                return;
            }

            ShowToast("Aloqa uzildi, qayta ulanmoqda...");
            // oldingi urinish javobsiz qolsa, 4 soniyadan keyin yangisi boshlanadi
            if (now < nextAttempt || (client != null && !client.Closed && now < nextAttempt + 2f)) return;
            CloseClient();
            client = Connect(true);
            nextAttempt = now + 2f;
        }

        private void FailOnline(string reason)
        {
            CloseClient();
            Reconnecting = false;
            OnlineError = reason;
            Online = OnlineState.Failed;
        }

        private void BeginOnline(int myId, int mapSeed, int territoryCount)
        {
            DisposeLayers();
            simulation = null;
            humanPlayerId = myId;
            PlayerProfile.LocalPlayer = myId;
            OpponentName = "Raqib";
            OnlineCoins = 0;
            OnlineRatingChange = 0;

            // Server/Room.cs dagi sozlamalar bilan bir xil bo'lishi shart
            config = new GameConfig { SoldierSpeed = 1.2f, SendGapDistance = 1.02f };
            seed = mapSeed;
            map = MapGenerator.Generate(seed, new MapGenConfig { ForcedTerritoryCount = territoryCount, PlayerCount = 2 });
            GameState state = MapStateBuilder.Build(map, config, myId);
            state.Players[0] = new Player(0, false);
            state.Players[1] = new Player(1, false);

            if (!SetupView(state))
            {
                FailOnline("Xaritani ochib bo'lmadi");
                return;
            }

            onlineMatch = new OnlineMatch(config, state, new OnlineWeaponRules());
            simulation = onlineMatch.Simulation;
            seenStrikes.Clear();
            onlineWinner = GameRules.NoWinner;
            resultSaved = true; // online'da level ochilmaydi, tangani server beradi
            lastSnapshotTime = Time.unscaledTime;
            Reconnecting = false;
            Online = OnlineState.Playing;
        }

        private void ApplyOnlineSnapshot(byte[] data)
        {
            if (onlineMatch == null) return;

            var payload = new byte[data.Length - 1];
            Array.Copy(data, 1, payload, 0, payload.Length);
            var old = new List<SoldierInTransit>(simulation.State.Soldiers);
            if (!onlineMatch.ApplySnapshot(payload)) return;

            lastSnapshotTime = Time.unscaledTime;
            KeepSoldierObjects(old, simulation.State.Soldiers);

            foreach (Strike strike in onlineMatch.Strikes)
            {
                if (seenStrikes.Add(strike.Id)) ShowStrike(strike);
            }
        }

        // SoldierLayer askarni obyekt bo'yicha taniydi: eskisini qayta ishlatsak, rasm titramaydi
        private static void KeepSoldierObjects(List<SoldierInTransit> old, List<SoldierInTransit> current)
        {
            for (int i = 0; i < current.Count; i++)
            {
                SoldierInTransit s = current[i];
                for (int j = 0; j < old.Count; j++)
                {
                    SoldierInTransit o = old[j];
                    if (o.OwnerId != s.OwnerId || o.FromId != s.FromId || o.ToId != s.ToId
                        || o.TotalTicks != s.TotalTicks || Mathf.Abs(s.ElapsedTicks - o.ElapsedTicks - 2) > 1) continue;

                    o.ElapsedTicks = s.ElapsedTicks;
                    current[i] = o;
                    old.RemoveAt(j);
                    break;
                }
            }
        }

        private void ShowStrike(Strike strike)
        {
            bool rocket = strike.Type == CommandType.Rocket;
            GameAudio.Play(rocket ? "rocket" : "tank");
            weapons.Launch(rocket, anchors[strike.FromId], anchors[strike.ToId], ColorOfOwner(strike.OwnerId),
                () =>
                {
                    GameAudio.Play("explosion");
                    GameAudio.Vibrate(80);
                },
                strike.TicksLeft / (float)config.TicksPerSecond);
        }

        private void FinishOnline(int winner)
        {
            onlineWinner = winner;
            Reconnecting = false;
            Online = OnlineState.Finished;
            CloseClient();
        }

        /// <summary>Ikki holat orasida askarlar silliq yurishi uchun o'tgan qadamlar.</summary>
        private float OnlineTickOffset()
        {
            if (Online != OnlineState.Playing) return 0f;
            return Mathf.Min(3f, (Time.unscaledTime - lastSnapshotTime) * config.TicksPerSecond);
        }

        private void SendCommand(CommandType type, int fromId, int toId)
        {
            if (client != null) client.Send(new NetCommand(type, fromId, toId).Encode());
        }
    }
}
