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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Telefonda sinash uchun localhost o'rniga noutbuk IP manzili yoziladi: ws://192.168.x.x:5000/ws
        public const string ServerUrl = "ws://localhost:5000/ws";
#else
        // CHIQARISHDAN OLDIN o'z domeningizni yozing. Faqat wss (shifrlangan) bo'lsin
        public const string ServerUrl = "wss://sizning-domeningiz.uz/ws";
#endif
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

        private readonly string[] playerNames = new string[OnlineSetup.Four];

        /// <summary>Oxirgi qidirilgan rejim: necha kishilik (2 yoki 4).</summary>
        public int OnlineSize { get; private set; }

        /// <summary>Raqibning ismi; server yubormasa "Raqib N".</summary>
        public string NameOf(int playerId)
        {
            if (playerId < 0 || playerId >= playerNames.Length) return "Raqib";
            return playerNames[playerId] ?? L.T("Raqib") + " " + (playerId + 1);
        }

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

        private static OnlineClient Connect(bool resume, long friendId = 0, int players = OnlineSetup.Duel)
        {
            string query = resume ? "?resume=1" : friendId > 0 ? "?friend=" + friendId : "?players=" + players;
            return new OnlineClient(ServerUrl + query, Token);
        }

        /// <summary>Hozir online o'yin ekranda (ketayotgan yoki tugagan).</summary>
        public bool IsOnlineMatch { get { return onlineMatch != null; } }

        /// <summary>Raqib qidiradi; friendId berilsa, faqat shu do'stni kutadi.</summary>
        public void SearchOnline(long friendId = 0, int players = OnlineSetup.Duel)
        {
            LeaveOnline();
            // do'st bilan o'yin har doim 2 kishilik
            OnlineSize = friendId > 0 ? OnlineSetup.Duel : players;
            client = Connect(false, friendId, OnlineSize);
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
                if (data.Length == 8 && data[0] == 1) BeginOnline(data[1], BitConverter.ToInt32(data, 2), data[6], data[7]);
                else if (data.Length > 1 && data[0] == 2) ApplyOnlineSnapshot(data);
                else if (data.Length == 3 && data[0] == 7)
                {
                    OnlineCoins = data[1];
                    OnlineRatingChange = (sbyte)data[2];
                }
                else if (data.Length == 2 && data[0] == 3) FinishOnline((sbyte)data[1]);
                else if (data.Length == 2 && data[0] == 4)
                    ShowToast(data[1] == 0 ? "Raqib uzildi, kutilmoqda..." : "Raqib qaytdi");
                else if (data.Length > 2 && data[0] == 6 && data[1] < playerNames.Length)
                    playerNames[data[1]] = System.Text.Encoding.UTF8.GetString(data, 2, data.Length - 2);
                else if (data.Length == 1 && data[0] == 5) FailOnline("O'yin allaqachon tugagan");
            }

            if (Online == OnlineState.Searching)
            {
                if (client.Closed) FailOnline("Serverga ulanib bo'lmadi");
                else if (Time.unscaledTime - searchStarted > (OnlineSize == OnlineSetup.Four ? SearchLimit * 2f : SearchLimit)) FailOnline(invitedFriend > 0 ? "Do'stingiz javob bermadi" : "Raqib topilmadi");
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

        private void BeginOnline(int myId, int mapSeed, int territoryCount, int players)
        {
            if (!OnlineSetup.IsValidPlayerCount(players) || myId >= players)
            {
                FailOnline("Server javobi noto'g'ri. O'yinni yangilang");
                return;
            }

            DisposeLayers();
            simulation = null;
            humanPlayerId = myId;
            PlayerProfile.LocalPlayer = myId;
            Array.Clear(playerNames, 0, playerNames.Length);
            OnlineSize = players;
            OnlineCoins = 0;
            OnlineRatingChange = 0;

            // server bilan bir xil sozlama: Core/Net/OnlineSetup.cs
            config = OnlineSetup.Config();
            seed = mapSeed;
            GameState state = OnlineSetup.Build(config, seed, territoryCount, players, out map);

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
            bool wasOut = simulation.State.Players[humanPlayerId].IsEliminated;
            if (!onlineMatch.ApplySnapshot(payload)) return;
            if (!wasOut && simulation.State.Players[humanPlayerId].IsEliminated && OnlineSize > OnlineSetup.Duel)
                ShowToast("Siz o'yindan chiqdingiz. Kuzating yoki Menyu'ni bosing");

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
