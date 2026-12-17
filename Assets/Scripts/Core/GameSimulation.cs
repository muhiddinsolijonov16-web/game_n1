using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Qat'iy qadamli simulyatsiya. Unity'ga bog'liq emas.</summary>
    public sealed class GameSimulation
    {
        private readonly GameConfig _config;
        private readonly int _spawnTicks;
        private readonly int _matchTicks;
        private readonly int _travelTicks;
        private double _accumulator;

        public GameState State { get; }

        public bool IsOver => State.Tick >= _matchTicks
            || (State.Players.Count > 1 && GameRules.AliveCount(State) <= 1);

        public float SecondsLeft => (_matchTicks - State.Tick) / (float)_config.TicksPerSecond;

        /// <summary>O'yin tugagan bo'lsa g'olib raqami, aks holda NoWinner.</summary>
        public int WinnerId => IsOver ? GameRules.FindWinner(State) : GameRules.NoWinner;

        /// <summary>Simulyatsiyani sozlama va holat bilan yaratadi.</summary>
        public GameSimulation(GameConfig config, GameState state)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            State = state ?? throw new ArgumentNullException(nameof(state));
            _spawnTicks = ToTicks(config.SpawnIntervalSeconds);
            _matchTicks = ToTicks(config.MatchSeconds);
            _travelTicks = ToTicks(config.TravelSeconds);
        }

        /// <summary>Buyruq: umumiy zaxiradan qo'shni hududga askar yuboradi.</summary>
        public bool SendSoldiers(int playerId, int fromId, int toId)
        {
            if (IsOver || !GameRules.CanSend(State, _config, playerId, fromId, toId)) return false;

            State.Players[playerId].Soldiers -= _config.SoldiersPerSend;
            for (int i = 0; i < _config.SoldiersPerSend; i++)
            {
                State.Soldiers.Add(new SoldierInTransit
                {
                    OwnerId = playerId,
                    FromId = fromId,
                    ToId = toId,
                    TotalTicks = _travelTicks
                });
            }
            return true;
        }

        /// <summary>O'tgan vaqtni yig'ib, to'liq qadamlarni bajaradi.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            _accumulator += deltaTime;
            double step = 1.0 / _config.TicksPerSecond;
            while (_accumulator >= step - 1e-9 && !IsOver)
            {
                _accumulator -= step;
                Step();
            }
        }

        /// <summary>Bitta qadam: askar chiqishi va yo'ldagi askarlar harakati.</summary>
        public void Step()
        {
            if (IsOver) return;
            State.Tick++;
            SpawnSoldiers();
            MoveSoldiers();
        }

        /// <summary>Har o'yinchiga o'z vaqtida bitta askar qo'shadi.</summary>
        private void SpawnSoldiers()
        {
            foreach (Player player in State.Players)
            {
                if (player.IsEliminated) continue;
                player.SpawnTicks++;
                if (player.SpawnTicks < _spawnTicks) continue;
                player.SpawnTicks = 0;
                player.Soldiers++;
            }
        }

        /// <summary>Askarlarni yuritadi va yetib kelganlarini hisoblaydi.</summary>
        private void MoveSoldiers()
        {
            var arrived = new List<SoldierInTransit>();
            foreach (SoldierInTransit soldier in State.Soldiers)
            {
                soldier.ElapsedTicks++;
                if (soldier.ElapsedTicks >= soldier.TotalTicks) arrived.Add(soldier);
            }
            State.Soldiers.RemoveAll(soldier => soldier.ElapsedTicks >= soldier.TotalTicks);

            foreach (SoldierInTransit soldier in arrived)
            {
                if (State.Players[soldier.OwnerId].IsEliminated) continue;
                GameRules.ApplyArrival(State, _config, soldier.OwnerId, soldier.ToId);
            }
        }

        /// <summary>Soniyani qadamlar soniga aylantiradi (kamida 1).</summary>
        private int ToTicks(float seconds)
        {
            return Math.Max(1, (int)Math.Round(seconds * _config.TicksPerSecond));
        }
    }
}