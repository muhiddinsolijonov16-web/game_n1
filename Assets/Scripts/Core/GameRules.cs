using System;

namespace Game.Core
{
    /// <summary>Qoidalar: yuborish, yetib kelish, chiqib ketish va g'olib.</summary>
    public static class GameRules
    {
        public const int NoWinner = -1;

        /// <summary>Qal'adan yuborish mumkin bo'lgan askarlar soni (jon minus qoladigan jon). Yuborib bo'lmasa 0.</summary>
        public static int SendableCount(GameConfig config, Territory from)
        {
            int keep = config.KeepHp < 1 ? 1 : config.KeepHp;
            int count = from.Hp - keep;
            return count > 0 ? count : 0;
        }

        /// <summary>O'yinchi shu yo'nalishga askar yubora olishini tekshiradi.</summary>
        public static bool CanSend(GameState state, GameConfig config, int playerId, int fromId, int toId)
        {
            if (!state.IsValidPlayer(playerId)) return false;
            if (!state.IsValidTerritory(fromId) || !state.IsValidTerritory(toId)) return false;

            Player player = state.Players[playerId];
            Territory from = state.Territories[fromId];
            if (player.IsEliminated) return false;
            if (from.OwnerId != playerId || !from.IsNeighbor(toId)) return false;
            return SendableCount(config, from) > 0;
        }

        /// <summary>Bitta askarning hududga yetib kelish natijasini qo'llaydi.</summary>
        public static void ApplyArrival(GameState state, GameConfig config, int attackerId, int toId)
        {
            Territory target = state.Territories[toId];
            if (target.OwnerId == attackerId)
            {
                if (target.Hp < MaxHpOf(state, config, attackerId)) target.Hp++;
                return;
            }

            target.Hp--;
            if (target.Hp > 0) return;

            int loserId = target.OwnerId;
            target.OwnerId = attackerId;
            target.Hp = config.CapturedHp;
            target.SpawnTicks = 0;
            if (loserId != Territory.Neutral && CountTerritories(state, loserId) == 0)
                Eliminate(state, loserId);
        }

        /// <summary>Shu o'yinchi qal'asining eng katta sig'imi (laboratoriya qo'shimchasi bilan).</summary>
        /// <summary>Neytral hududlar = o'yinchilar boshlang'ich askarining o'rtachasi. O'yin boshida chaqiriladi.</summary>
        public static void SetNeutralToAverage(GameState state)
        {
            int sum = 0, count = 0;
            foreach (Territory t in state.Territories)
                if (t.OwnerId != Territory.Neutral) { sum += t.Hp; count++; }
            if (count == 0) return;
            int average = System.Math.Max(1, (int)System.Math.Round((double)sum / count, System.MidpointRounding.AwayFromZero));
            foreach (Territory t in state.Territories)
                if (t.OwnerId == Territory.Neutral) t.Hp = average;
        }

        public static int MaxHpOf(GameState state, GameConfig config, int playerId) =>
            config.MaxHp + (state.IsValidPlayer(playerId) ? state.Players[playerId].CapacityBonus : 0);

        /// <summary>
        /// Qurol zarbasi: jondan 'damage' ayiradi. Zarba jondan katta bo'lsa hudud hujumchiga o'tadi
        /// va ortgan kuch uning joni bo'ladi (10 jonli hududga 25 zarba = hujumchida 15).
        /// </summary>
        public static void ApplyStrike(GameState state, GameConfig config, int attackerId, int toId, int damage)
        {
            Territory target = state.Territories[toId];
            if (target.OwnerId == attackerId) return;
            // o'yindan chiqqan o'yinchining havodagi quroli hudud egallamaydi
            if (state.IsValidPlayer(attackerId) && state.Players[attackerId].IsEliminated) return;

            int left = target.Hp - damage;
            if (left > 0)
            {
                target.Hp = left;
                return;
            }

            int loserId = target.OwnerId;
            target.OwnerId = attackerId;
            target.Hp = Math.Min(MaxHpOf(state, config, attackerId), Math.Max(1, -left));
            target.SpawnTicks = 0;
            if (loserId != Territory.Neutral && CountTerritories(state, loserId) == 0)
                Eliminate(state, loserId);
        }

        /// <summary>O'yinni tark etgan o'yinchi: hududlari neytral bo'ladi, o'zi o'yindan chiqadi.</summary>
        public static void Forfeit(GameState state, int playerId)
        {
            if (!state.IsValidPlayer(playerId) || state.Players[playerId].IsEliminated) return;
            foreach (Territory territory in state.Territories)
            {
                if (territory.OwnerId != playerId) continue;
                territory.OwnerId = Territory.Neutral;
                territory.SpawnTicks = 0;
            }
            Eliminate(state, playerId);
        }

        /// <summary>O'yinchini o'yindan chiqaradi va yo'ldagi askarlarini o'chiradi.</summary>
        private static void Eliminate(GameState state, int playerId)
        {
            Player player = state.Players[playerId];
            player.IsEliminated = true;
            state.Soldiers.RemoveAll(soldier => soldier.OwnerId == playerId);
        }

        /// <summary>O'yinchining hududlari sonini qaytaradi.</summary>
        public static int CountTerritories(GameState state, int playerId)
        {
            int count = 0;
            foreach (Territory territory in state.Territories)
                if (territory.OwnerId == playerId) count++;
            return count;
        }

        /// <summary>O'yinchi hududlarining jami joni (= qal'alardagi jami askar).</summary>
        public static int TotalHp(GameState state, int playerId)
        {
            int total = 0;
            foreach (Territory territory in state.Territories)
                if (territory.OwnerId == playerId) total += territory.Hp;
            return total;
        }

        /// <summary>Xaritaning necha foizi o'yinchida ekanini qaytaradi.</summary>
        public static int ControlPercent(GameState state, int playerId)
        {
            if (state.Territories.Count == 0) return 0;
            return CountTerritories(state, playerId) * 100 / state.Territories.Count;
        }

        /// <summary>O'yinda qolgan o'yinchilar soni.</summary>
        public static int AliveCount(GameState state)
        {
            int count = 0;
            foreach (Player player in state.Players)
                if (!player.IsEliminated) count++;
            return count;
        }

        /// <summary>Hudud soni, teng bo'lsa jami jon bo'yicha g'olib. Durangda NoWinner.</summary>
        public static int FindWinner(GameState state)
        {
            int winner = NoWinner;
            int bestCount = -1;
            int bestHp = -1;
            foreach (Player player in state.Players)
            {
                if (player.IsEliminated) continue;
                int count = CountTerritories(state, player.Id);
                int hp = TotalHp(state, player.Id);
                if (count > bestCount || (count == bestCount && hp > bestHp))
                {
                    winner = player.Id;
                    bestCount = count;
                    bestHp = hp;
                }
                else if (count == bestCount && hp == bestHp)
                {
                    winner = NoWinner;
                }
            }
            return winner;
        }
    }
}