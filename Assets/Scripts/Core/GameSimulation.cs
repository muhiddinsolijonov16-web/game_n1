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
        private readonly int _gapTicks;
        private double _accumulator;

        public GameState State { get; }

        public bool IsOver => State.Tick >= _matchTicks
            || IsHumanEliminated
            || (State.Players.Count > 1 && GameRules.AliveCount(State) <= 1);

        /// <summary>
        /// Offline: yagona odam o'yinchi hamma hududini yo'qotdimi (shunda o'yin darhol tugaydi).
        /// Online'da odamlar bir nechta: bittasi chiqib qolsa, qolganlar o'ynayveradi.
        /// </summary>
        public bool IsHumanEliminated
        {
            get
            {
                int humans = 0;
                bool eliminated = false;
                foreach (Player player in State.Players)
                {
                    if (player.IsBot) continue;
                    humans++;
                    eliminated |= player.IsEliminated;
                }
                return humans == 1 && eliminated;
            }
        }

        public float SecondsLeft => (_matchTicks - State.Tick) / (float)_config.TicksPerSecond;

        /// <summary>O'yin tugagan bo'lsa g'olib raqami, aks holda NoWinner.</summary>
        public int WinnerId => IsOver ? GameRules.FindWinner(State) : GameRules.NoWinner;

        /// <summary>
        /// Joriy qadam ichida o'tgan ulush (0..1). Ko'rinishda askarlar harakatini
        /// qadamlar orasida silliq ko'rsatish uchun ishlatiladi (qoidalarga ta'sir qilmaydi).
        /// </summary>
        public float TickFraction
        {
            get
            {
                double step = 1.0 / _config.TicksPerSecond;
                double fraction = _accumulator / step;
                if (fraction < 0.0) fraction = 0.0;
                if (fraction > 1.0) fraction = 1.0;
                return (float)fraction;
            }
        }

        /// <summary>Simulyatsiyani sozlama va holat bilan yaratadi.</summary>
        public GameSimulation(GameConfig config, GameState state)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            State = state ?? throw new ArgumentNullException(nameof(state));
            _spawnTicks = ToTicks(config.SpawnIntervalSeconds);
            _matchTicks = ToTicks(config.MatchSeconds);
            _travelTicks = ToTicks(config.TravelSeconds);
            _gapTicks = ComputeGapTicks();
        }

        /// <summary>
        /// Buyruq: qal'adan qo'shni hududga askar yuboradi. Qal'ada KeepHp qoladi, qolgan jon askar bo'lib chiqadi
        /// (qal'aning joni shuncha kamayadi). Askarlar bir qatorda ketma-ket chiqadi:
        /// i-askarning ElapsedTicks qiymati manfiy bilan boshlanadi (hali chiqmagan, kutmoqda).
        /// </summary>
        public bool SendSoldiers(int playerId, int fromId, int toId)
        {
            if (IsOver || !GameRules.CanSend(State, _config, playerId, fromId, toId)) return false;

            Territory from = State.Territories[fromId];
            int count = GameRules.SendableCount(_config, from);
            if (count <= 0) return false;

            from.Hp -= count;
            int travelTicks = TravelTicksFor(fromId, toId);
            for (int i = 0; i < count; i++)
            {
                State.Soldiers.Add(new SoldierInTransit
                {
                    OwnerId = playerId,
                    FromId = fromId,
                    ToId = toId,
                    TotalTicks = travelTicks,
                    ElapsedTicks = -i * _gapTicks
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

        /// <summary>Bitta qadam: qal'alarda askar chiqishi va yo'ldagi askarlar harakati.</summary>
        public void Step()
        {
            if (IsOver) return;
            State.Tick++;
            SpawnSoldiers();
            MoveSoldiers();
        }

        /// <summary>Har bir o'yinchi qal'asiga o'z vaqtida +1 jon (askar) qo'shadi. Neytral qal'a va to'la qal'a chiqarmaydi.</summary>
        private void SpawnSoldiers()
        {
            foreach (Territory territory in State.Territories)
            {
                if (territory.OwnerId == Territory.Neutral) continue;
                if (!State.IsValidPlayer(territory.OwnerId) || State.Players[territory.OwnerId].IsEliminated) continue;

                territory.SpawnTicks++;
                if (territory.SpawnTicks < _spawnTicks) continue;
                territory.SpawnTicks = 0;
                if (territory.Hp < GameRules.MaxHpOf(State, _config, territory.OwnerId)) territory.Hp++;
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

        /// <summary>
        /// Ikki hudud orasidagi yo'l vaqti (qadamlarda). Tezlik berilgan bo'lsa masofaga bog'liq,
        /// aks holda hamma yo'l uchun bir xil (TravelSeconds).
        /// </summary>
        private int TravelTicksFor(int fromId, int toId)
        {
            if (_config.SoldierSpeed <= 0f || !State.IsValidTerritory(fromId) || !State.IsValidTerritory(toId))
            {
                return _travelTicks;
            }

            Territory from = State.Territories[fromId];
            Territory to = State.Territories[toId];
            double dx = from.X - to.X;
            double dy = from.Y - to.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            return ToTicks((float)(distance / _config.SoldierSpeed));
        }

        /// <summary>Ketma-ket chiqayotgan askarlar orasidagi qadamlar soni (0 = hammasi bir vaqtda).</summary>
        private int ComputeGapTicks()
        {
            if (_config.SoldierSpeed <= 0f || _config.SendGapDistance <= 0f) return 0;
            double seconds = _config.SendGapDistance / _config.SoldierSpeed;
            return Math.Max(1, (int)Math.Round(seconds * _config.TicksPerSecond));
        }

        /// <summary>Soniyani qadamlar soniga aylantiradi (kamida 1).</summary>
        private int ToTicks(float seconds)
        {
            return Math.Max(1, (int)Math.Round(seconds * _config.TicksPerSecond));
        }
    }
}