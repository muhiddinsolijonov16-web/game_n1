using System;

namespace Game.Core
{
    /// <summary>
    /// Kompyuter raqib. Sof C#: Unity'ga bog'liq emas, keyin serverda ham ishlaydi.
    /// Har "o'ylash oralig'ida" har bir bot bitta buyruq beradi. Ustuvorlik:
    /// 1) egallab bo'ladigan qo'shni hududga hujum; 2) orqadagi qal'adan oldingi chiziqqa yordam;
    /// 3) qal'a to'lib qolsa, eng zaif qo'shniga bosim.
    /// </summary>
    public sealed class BotController
    {
        private readonly GameSimulation _simulation;
        private readonly GameConfig _config;
        private readonly int _thinkTicks;
        private int _nextThinkTick;
        private readonly float _speed;
        private readonly bool _coordinated;

        /// <summary>Bot yaratadi. thinkSeconds qancha kichik bo'lsa, bot shuncha kuchli.</summary>
        public BotController(GameSimulation simulation, GameConfig config, float thinkSeconds = 2f,
            float speed = 1f, bool coordinated = false)
        {
            _speed = Math.Max(0.1f, speed);
            _coordinated = coordinated;
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _thinkTicks = Math.Max(1, (int)Math.Round(thinkSeconds * config.TicksPerSecond));
            _nextThinkTick = _thinkTicks;
        }

        /// <summary>Har kadrda (yoki har qadamdan keyin) chaqiriladi. Vaqti kelmagan bo'lsa hech narsa qilmaydi.</summary>
        public void Update()
        {
            if (_simulation.IsOver || _simulation.State.Tick < _nextThinkTick) return;
            _nextThinkTick = _simulation.State.Tick + _thinkTicks;

            foreach (Player player in _simulation.State.Players)
            {
                if (player.IsBot && !player.IsEliminated) Act(player.Id);
            }
        }

        /// <summary>Bitta bot uchun bitta buyruq. Buyruq berilsa true.</summary>
        public bool Act(int playerId)
        {
            return TryCapture(playerId) || (_coordinated && TryJointAttack(playerId))
                || TrySupport(playerId) || TryPressure(playerId);
        }

        /// <summary>Eng kam askar talab qiladigan, egallab bo'ladigan nishonga hujum qiladi.</summary>
        private bool TryCapture(int playerId)
        {
            GameState state = _simulation.State;
            int bestFrom = -1;
            int bestTo = -1;
            int bestNeed = int.MaxValue;

            foreach (Territory from in state.Territories)
            {
                if (from.OwnerId != playerId) continue;
                int available = GameRules.SendableCount(_config, from);

                foreach (int toId in from.Neighbors)
                {
                    Territory to = state.Territories[toId];
                    if (to.OwnerId == playerId) continue;

                    int incoming = Incoming(playerId, toId);
                    // o'yinchi qal'asi yo'l davomida o'sadi, shuning uchun bitta ortiqcha askar
                    int need = to.Hp + (to.OwnerId == Territory.Neutral ? 0 : 1);
                    if (incoming >= need) continue; // yetarli askar allaqachon yo'lda

                    if (available >= need - incoming && need < bestNeed)
                    {
                        bestNeed = need;
                        bestFrom = from.Id;
                        bestTo = toId;
                    }
                }
            }

            return bestFrom >= 0 && Send(playerId, bestFrom, bestTo);
        }

        // Bitta qal'a yetmasa, nishonga qo'shni qal'alarning hammasidan birga hujum qiladi
        private bool TryJointAttack(int playerId)
        {
            GameState state = _simulation.State;
            foreach (Territory to in state.Territories)
            {
                if (to.OwnerId == playerId) continue;
                int need = to.Hp + (to.OwnerId == Territory.Neutral ? 0 : 1) - Incoming(playerId, to.Id);
                if (need <= 0) continue;

                int total = 0;
                foreach (int id in to.Neighbors)
                {
                    Territory from = state.Territories[id];
                    if (from.OwnerId == playerId) total += GameRules.SendableCount(_config, from);
                }
                if (total < need) continue;

                bool sent = false;
                foreach (int id in to.Neighbors)
                    if (state.Territories[id].OwnerId == playerId && Send(playerId, id, to.Id)) sent = true;
                if (sent) return true;
            }
            return false;
        }

        // askar yuborish va yangi chiqqanlarni bot tezligiga moslash
        private bool Send(int playerId, int fromId, int toId)
        {
            var soldiers = _simulation.State.Soldiers;
            int before = soldiers.Count;
            if (!_simulation.SendSoldiers(playerId, fromId, toId)) return false;
            for (int i = before; i < soldiers.Count; i++)
            {
                soldiers[i].TotalTicks = Math.Max(1, (int)Math.Round(soldiers[i].TotalTicks / _speed));
                soldiers[i].ElapsedTicks = (int)Math.Round(soldiers[i].ElapsedTicks / _speed);
            }
            return true;
        }

        /// <summary>Atrofida dushmani yo'q qal'a askarini chegaradagi qo'shni qal'aga yuboradi.</summary>
        private bool TrySupport(int playerId)
        {
            GameState state = _simulation.State;
            foreach (Territory from in state.Territories)
            {
                if (from.OwnerId != playerId || IsFront(playerId, from)) continue;
                if (from.Hp < GameRules.MaxHpOf(state, _config, playerId) / 2) continue;

                int bestTo = -1;
                int bestHp = int.MaxValue;
                bool bestIsFront = false;
                foreach (int toId in from.Neighbors)
                {
                    Territory to = state.Territories[toId];
                    bool front = IsFront(playerId, to);
                    if ((front && !bestIsFront) || (front == bestIsFront && to.Hp < bestHp))
                    {
                        bestTo = toId;
                        bestHp = to.Hp;
                        bestIsFront = front;
                    }
                }

                if (bestTo >= 0 && Send(playerId, from.Id, bestTo)) return true;
            }

            return false;
        }

        /// <summary>Qal'a deyarli to'lgan bo'lsa, eng zaif begona qo'shniga hujum qiladi (askar bekor o'smasin).</summary>
        private bool TryPressure(int playerId)
        {
            GameState state = _simulation.State;
            foreach (Territory from in state.Territories)
            {
                if (from.OwnerId != playerId || from.Hp < GameRules.MaxHpOf(state, _config, playerId) - 2) continue;

                int bestTo = -1;
                int bestHp = int.MaxValue;
                foreach (int toId in from.Neighbors)
                {
                    Territory to = state.Territories[toId];
                    if (to.OwnerId != playerId && to.Hp < bestHp)
                    {
                        bestTo = toId;
                        bestHp = to.Hp;
                    }
                }

                if (bestTo >= 0 && Send(playerId, from.Id, bestTo)) return true;
            }

            return false;
        }

        /// <summary>Qal'aning begona (dushman yoki neytral) qo'shnisi bormi.</summary>
        private bool IsFront(int playerId, Territory territory)
        {
            foreach (int id in territory.Neighbors)
            {
                if (_simulation.State.Territories[id].OwnerId != playerId) return true;
            }
            return false;
        }

        /// <summary>Shu nishonga yo'lda ketayotgan o'z askarlari soni.</summary>
        private int Incoming(int playerId, int toId)
        {
            int count = 0;
            foreach (SoldierInTransit soldier in _simulation.State.Soldiers)
            {
                if (soldier.OwnerId == playerId && soldier.ToId == toId) count++;
            }
            return count;
        }
    }
}