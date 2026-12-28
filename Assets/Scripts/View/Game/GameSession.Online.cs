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
        private const string ServerUrl = "ws://localhost:5000/ws";
        private const float SilenceLimit = 6f; // shuncha soniya holat kelmasa, aloqa uzilgan

        private OnlineClient client;
        private OnlineMatch onlineMatch;
        private float lastSnapshotTime;
        private int onlineWinner = GameRules.NoWinner;
        private readonly HashSet<int> seenStrikes = new HashSet<int>();

        public OnlineState Online { get; private set; }

        /// <summary>Hozir online o'yin ekranda (ketayotgan yoki tugagan).</summary>
        public bool IsOnlineMatch { get { return onlineMatch != null; } }

        public void SearchOnline()
        {
            LeaveOnline();
            client = new OnlineClient(ServerUrl);
            Online = OnlineState.Searching;
            Application.runInBackground = true;
        }

        /// <summary>Ulanishni uzadi va offline holatiga qaytaradi.</summary>
        public void LeaveOnline()
        {
            CloseClient();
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
                else if (data.Length == 2 && data[0] == 3) FinishOnline((sbyte)data[1]);
            }

            if (client == null) return;
            bool silent = Online == OnlineState.Playing && Time.unscaledTime - lastSnapshotTime > SilenceLimit;
            if (client.Closed || silent)
            {
                CloseClient();
                Online = OnlineState.Failed;
            }
        }

        private void BeginOnline(int myId, int mapSeed, int territoryCount)
        {
            DisposeLayers();
            simulation = null;
            humanPlayerId = myId;
            PlayerProfile.LocalPlayer = myId;

            // Server/Room.cs dagi sozlamalar bilan bir xil bo'lishi shart
            config = new GameConfig { SoldierSpeed = 1.2f, SendGapDistance = 1.02f };
            seed = mapSeed;
            map = MapGenerator.Generate(seed, new MapGenConfig { ForcedTerritoryCount = territoryCount, PlayerCount = 2 });
            GameState state = MapStateBuilder.Build(map, config, myId);
            state.Players[0] = new Player(0, false);
            state.Players[1] = new Player(1, false);

            if (!SetupView(state))
            {
                CloseClient();
                Online = OnlineState.Failed;
                return;
            }

            onlineMatch = new OnlineMatch(config, state, new OnlineWeaponRules());
            simulation = onlineMatch.Simulation;
            seenStrikes.Clear();
            onlineWinner = GameRules.NoWinner;
            resultSaved = true; // online'da level ochilmaydi va tanga berilmaydi
            lastSnapshotTime = Time.unscaledTime;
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
