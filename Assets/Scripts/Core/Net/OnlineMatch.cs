using System;
using System.Collections.Generic;
using System.IO;

namespace Game.Core.Net
{
    /// <summary>Online o'yinda qurol sonlari (ikkala o'yinchi uchun bir xil).</summary>
    public sealed class OnlineWeaponRules
    {
        public int TankCost = 8;
        public int RocketCost = 10;
        public int TankDamage = 10;
        public int RocketDamage = 10;
        public int FlightTicks = 20;
    }

    /// <summary>
    /// Host buyruqlarni tekshiradi va simulyatsiyani yuritadi; mehmon faqat holat nusxasini qabul qiladi.
    /// </summary>
    public sealed class OnlineMatch
    {
        private readonly GameConfig _config;
        private readonly OnlineWeaponRules _weapons;
        private int _nextStrikeId;
        private double _accumulator;
        private readonly Loadout[] _loadouts;
        private readonly int[] _eliminatedAt; // -1 = hali o'yinda (o'rinlarni hisoblash uchun)

        public GameSimulation Simulation { get; }
        public List<Strike> Strikes { get; } = new List<Strike>();

        /// <summary>Bir xil seed'dan qurilgan holat ustida o'yin yaratadi.</summary>
        public OnlineMatch(GameConfig config, GameState state, OnlineWeaponRules weapons,
            Loadout[] loadouts = null)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _weapons = weapons ?? throw new ArgumentNullException(nameof(weapons));
            Simulation = new GameSimulation(config, state);
            _loadouts = loadouts;
            _eliminatedAt = new int[state.Players.Count];
            for (int i = 0; i < _eliminatedAt.Length; i++) _eliminatedAt[i] = -1;

            // boshlang'ich qo'shimcha askarlar (faqat serverda beriladi)
            foreach (Territory territory in state.Territories)
            {
                Loadout loadout = LoadoutOf(territory.OwnerId);
                if (loadout == null) continue;
                state.Players[territory.OwnerId].CapacityBonus = loadout.CapacityBonus;
                territory.Hp = Math.Min(GameRules.MaxHpOf(state, config, territory.OwnerId), territory.Hp + loadout.BonusHp);
            }
            GameRules.SetNeutralToAverage(state);
        }

        private Loadout LoadoutOf(int playerId) =>
            _loadouts != null && playerId >= 0 && playerId < _loadouts.Length ? _loadouts[playerId] : null;

        // askar yuborish va yangi chiqqanlarni egasining tezligiga moslash
        private bool Send(int playerId, int fromId, int toId)
        {
            List<SoldierInTransit> soldiers = Simulation.State.Soldiers;
            int before = soldiers.Count;
            if (!Simulation.SendSoldiers(playerId, fromId, toId)) return false;

            float speed = LoadoutOf(playerId)?.SpeedMultiplier ?? 1f;
            for (int i = before; i < soldiers.Count; i++)
            {
                SoldierInTransit soldier = soldiers[i];
                soldier.TotalTicks = Math.Max(1, (int)Math.Round(soldier.TotalTicks / speed));
                soldier.ElapsedTicks = (int)Math.Round(soldier.ElapsedTicks / speed);
            }
            return true;
        }

        /// <summary>Host: o'yinchi buyrug'ini tekshirib bajaradi.</summary>
        public bool Execute(int playerId, NetCommand command)
        {
            GameState state = Simulation.State;
            if (Simulation.IsOver || !state.IsValidPlayer(playerId)) return false;
            if (command.Type == CommandType.Send)
                return Send(playerId, command.FromId, command.ToId);
            if (command.Type != CommandType.Tank && command.Type != CommandType.Rocket) return false;
            if (!state.IsValidTerritory(command.FromId) || !state.IsValidTerritory(command.ToId)) return false;

            bool tank = command.Type == CommandType.Tank;
            Loadout loadout = LoadoutOf(playerId);
            if (loadout != null && !loadout.CanUse(tank ? Economy.Tank : Economy.Rocket)) return false;
            int cost = tank ? _weapons.TankCost : _weapons.RocketCost;
            Territory from = state.Territories[command.FromId];
            if (state.Players[playerId].IsEliminated || from.OwnerId != playerId || from.Hp <= cost) return false;
            if (state.Territories[command.ToId].OwnerId == playerId) return false;
            if (tank && !from.IsNeighbor(command.ToId)) return false;

            from.Hp -= cost;
            Strikes.Add(new Strike
            {
                Id = _nextStrikeId++,
                Type = command.Type,
                OwnerId = playerId,
                FromId = command.FromId,
                ToId = command.ToId,
                TicksLeft = _weapons.FlightTicks
            });
            return true;
        }

        /// <summary>Host: vaqtni yuritadi. Qurollar ham qadam bilan uchadi.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            _accumulator += deltaTime;
            double step = 1.0 / _config.TicksPerSecond;
            while (_accumulator >= step - 1e-9 && !Simulation.IsOver)
            {
                _accumulator -= step;
                Simulation.Step();
                StepStrikes();
                MarkEliminated();
            }
        }

        /// <summary>Host: o'yinchi o'yinni tark etdi yoki uzilib qaytmadi.</summary>
        public void Forfeit(int playerId)
        {
            GameRules.Forfeit(Simulation.State, playerId);
            Strikes.RemoveAll(s => s.OwnerId == playerId);
            MarkEliminated();
        }

        private void MarkEliminated()
        {
            for (int i = 0; i < _eliminatedAt.Length; i++)
                if (_eliminatedAt[i] < 0 && Simulation.State.Players[i].IsEliminated)
                    _eliminatedAt[i] = Simulation.State.Tick;
        }

        /// <summary>
        /// O'rinlar (0 = birinchi). O'yinda qolganlar hudud, keyin jon bo'yicha;
        /// chiqib ketganlar qancha kech chiqsa, shuncha yuqori. Teng natija = teng o'rin.
        /// </summary>
        public int[] Places()
        {
            GameState state = Simulation.State;
            var scores = new long[state.Players.Count];
            for (int i = 0; i < scores.Length; i++)
                scores[i] = state.Players[i].IsEliminated
                    ? _eliminatedAt[i]
                    : 1000000000000L + GameRules.CountTerritories(state, i) * 1000000L + GameRules.TotalHp(state, i);

            var places = new int[scores.Length];
            for (int i = 0; i < scores.Length; i++)
                for (int j = 0; j < scores.Length; j++)
                    if (scores[j] > scores[i]) places[i]++;
            return places;
        }

        /// <summary>Uchayotgan qurollarni siljitadi va yetganini qo'llaydi.</summary>
        private void StepStrikes()
        {
            for (int i = 0; i < Strikes.Count; i++)
            {
                Strike strike = Strikes[i];
                if (--strike.TicksLeft > 0) continue;
                Strikes.RemoveAt(i--);
                int damage = strike.Type == CommandType.Tank ? _weapons.TankDamage : _weapons.RocketDamage;
                damage += LoadoutOf(strike.OwnerId)?.ExtraDamage(
                    strike.Type == CommandType.Tank ? Economy.Tank : Economy.Rocket) ?? 0;
                GameRules.ApplyStrike(Simulation.State, _config, strike.OwnerId, strike.ToId, damage);
            }
        }

        /// <summary>Host: to'liq holatni baytlarga yozadi.</summary>
        public byte[] WriteSnapshot()
        {
            GameState state = Simulation.State;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(state.Tick);
                writer.Write((byte)state.Players.Count);
                foreach (Player player in state.Players) writer.Write(player.IsEliminated);

                writer.Write((byte)state.Territories.Count);
                foreach (Territory t in state.Territories)
                {
                    writer.Write((sbyte)t.OwnerId);
                    writer.Write((short)t.Hp);
                }

                writer.Write((ushort)state.Soldiers.Count);
                foreach (SoldierInTransit s in state.Soldiers)
                {
                    writer.Write((byte)s.OwnerId);
                    writer.Write((byte)s.FromId);
                    writer.Write((byte)s.ToId);
                    writer.Write((short)s.ElapsedTicks);
                    writer.Write((short)s.TotalTicks);
                }

                writer.Write((byte)Strikes.Count);
                foreach (Strike s in Strikes)
                {
                    writer.Write(s.Id);
                    writer.Write((byte)s.Type);
                    writer.Write((byte)s.OwnerId);
                    writer.Write((byte)s.FromId);
                    writer.Write((byte)s.ToId);
                    writer.Write((short)s.TicksLeft);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>Mehmon: hostdan kelgan holatni qo'llaydi. Eski yoki boshqa xaritaniki bo'lsa false.</summary>
        public bool ApplySnapshot(byte[] data)
        {
            if (data == null) return false;
            GameState state = Simulation.State;
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(data)))
                {
                    int tick = reader.ReadInt32();
                    if (tick < state.Tick || reader.ReadByte() != state.Players.Count) return false;
                    var eliminated = new bool[state.Players.Count];
                    for (int i = 0; i < eliminated.Length; i++) eliminated[i] = reader.ReadBoolean();

                    if (reader.ReadByte() != state.Territories.Count) return false;
                    var owners = new int[state.Territories.Count];
                    var hps = new int[state.Territories.Count];
                    for (int i = 0; i < owners.Length; i++)
                    {
                        owners[i] = reader.ReadSByte();
                        hps[i] = reader.ReadInt16();
                    }

                    var soldiers = new List<SoldierInTransit>();
                    for (int i = reader.ReadUInt16(); i > 0; i--)
                        soldiers.Add(new SoldierInTransit
                        {
                            OwnerId = reader.ReadByte(),
                            FromId = reader.ReadByte(),
                            ToId = reader.ReadByte(),
                            ElapsedTicks = reader.ReadInt16(),
                            TotalTicks = reader.ReadInt16()
                        });

                    var strikes = new List<Strike>();
                    for (int i = reader.ReadByte(); i > 0; i--)
                        strikes.Add(new Strike
                        {
                            Id = reader.ReadInt32(),
                            Type = (CommandType)reader.ReadByte(),
                            OwnerId = reader.ReadByte(),
                            FromId = reader.ReadByte(),
                            ToId = reader.ReadByte(),
                            TicksLeft = reader.ReadInt16()
                        });

                    // hammasi to'liq o'qilgandan keyingina holat o'zgartiriladi
                    state.Tick = tick;
                    for (int i = 0; i < eliminated.Length; i++) state.Players[i].IsEliminated = eliminated[i];
                    for (int i = 0; i < owners.Length; i++)
                    {
                        state.Territories[i].OwnerId = owners[i];
                        state.Territories[i].Hp = hps[i];
                    }
                    state.Soldiers.Clear();
                    state.Soldiers.AddRange(soldiers);
                    Strikes.Clear();
                    Strikes.AddRange(strikes);
                    return true;
                }
            }
            catch (EndOfStreamException)
            {
                return false;
            }
        }
    }
}
