using System;
using System.Text;

namespace Game.Core
{
    /// <summary>Narx va mukofotlar. Server ham, o'yin ham shu fayldan oladi.</summary>
    public static class Economy
    {
        // kuchaytirishlar tartibi: 0 tezlik, 1 jon, 2 tank, 3 raketa, 4 sig'im
        public const int Speed = 0, StartHp = 1, Tank = 2, Rocket = 3, Capacity = 4, UpgradeCount = 5;
        public const int CapacityStep = 2; // har daraja qal'a sig'imiga +2 (20 dan 30 gacha)
        // profil matnida birinchi 4 daraja eski joyida, keyingilari oxirida turadi
        public const int FirstLevelCount = 4;

        public const int MaxLevel = 5;
        public const float SpeedStep = 0.08f;
        public const int BaseDamage = 10;

        public const int FreeSkins = 4;
        public const int FreeSkinMask = 15; // 0-3 skinlar
        public const int MilitarySkin = 8;
        public static readonly int[] SkinPrices = { 0, 0, 0, 0, 200, 300, 500, 800, 50 };

        public const int OnlineWinReward = 20;

        // ------------------------------------------------ olmos paketlari (pulga)
        // Play Console'dagi mahsulot ID'lari shu yozuvlar bilan AYNAN bir xil bo'lishi kerak
        public static readonly string[] GemProducts =
            { "gems_100", "gems_550", "gems_1200", "gems_2500", "gems_6500", "gems_12000" };
        public static readonly int[] GemPackSizes = { 100, 550, 1200, 2500, 6500, 12000 };

        // ------------------------------------------------ kunlik vazifalar
        public const int QuestPlay = 0, QuestMinutes = 1, QuestWin = 2, QuestOnline = 3, QuestChest = 4;
        public const int QuestCount = 4;
        // vazifa maqsadi: 3 ta jang, 10 daqiqa, 2 ta g'alaba, 1 ta online jang
        public static readonly int[] QuestTargets = { 3, 10, 2, 1 };
        // oxirgisi - hamma vazifa uchun sandiq. Kuniga eng ko'pi 230 tanga
        public static readonly int[] QuestRewards = { 40, 30, 60, 50, 50 };
        public const int AllQuestsMask = 15;

        /// <summary>Toshkent vaqti bo'yicha kun raqami (server ham, o'yin ham shunday sanaydi).</summary>
        public static int DayOf(DateTime utc) => (int)(utc.AddHours(5).Date - new DateTime(1970, 1, 1)).TotalDays;

        // ------------------------------------------------ almashtirish
        // har bir taklif: tanga o'zgarishi va olmos o'zgarishi
        public static readonly int[] ExchangeCoins = { -1000, 200, 1200, 2600 };
        public static readonly int[] ExchangeGems = { 20, -10, -50, -100 };

        public const int StartRating = 1000;
        public const int RatingK = 32;
        // bir juftlikning 24 soatdagi shuncha o'yini reyting va tanga beradi
        public const int RatedGamesPerPair = 3;

        // bundan qisqa online o'yin tanga bermaydi (darhol taslim bo'lib tanga yig'ishga qarshi)
        public const int MinRewardSeconds = 30;
        // online o'yindan bir kunda shundan ko'p tanga olinmaydi (ko'p hisobli aldashga qarshi)
        public const int OnlineDailyCoinCap = 100;

        /// <summary>
        /// Elo reytingining o'zgarishi: har bir o'yinchi qolganlarning har biri bilan solishtiriladi.
        /// places: 0 = birinchi. rated[i, j] = false bo'lsa, bu juftlik hisobga olinmaydi.
        /// </summary>
        public static int[] RatingChanges(int[] ratings, int[] places, bool[,] rated = null)
        {
            var changes = new int[ratings.Length];
            for (int i = 0; i < ratings.Length; i++)
            {
                double sum = 0;
                for (int j = 0; j < ratings.Length; j++)
                {
                    if (i == j || (rated != null && !rated[i, j])) continue;
                    double score = places[i] < places[j] ? 1.0 : places[i] > places[j] ? 0.0 : 0.5;
                    sum += score - 1.0 / (1.0 + Math.Pow(10.0, (ratings[j] - ratings[i]) / 400.0));
                }
                int change = (int)Math.Round(RatingK * sum / Math.Max(1, ratings.Length - 1), MidpointRounding.AwayFromZero);
                changes[i] = Math.Max(-ratings[i], change);
            }

            // yagona g'olib har doim kamida +1 oladi (juda kuchsiz raqibni yengsa ham)
            int winner = -1, firsts = 0;
            for (int i = 0; i < places.Length; i++)
                if (places[i] == 0) { winner = i; firsts++; }
            if (firsts == 1 && changes[winner] < 1)
                for (int j = 0; j < ratings.Length; j++)
                    if (j != winner && (rated == null || rated[winner, j])) { changes[winner] = 1; break; }
            return changes;
        }

        public static int LevelReward(int level) => 20 + level * 3;

        /// <summary>Hozirgi darajadan keyingisiga o'tish narxi (tangada).</summary>
        public static int PriceOf(int upgrade, int level) =>
            (level + 1) * (upgrade == Rocket ? 100 : upgrade == Tank ? 60 : upgrade == Capacity ? 40 : 30);

        /// <summary>Askar to'liq bo'lsa tank, tank to'liq bo'lsa raketa ochiladi.</summary>
        public static bool IsOpen(int upgrade, int[] levels)
        {
            if (upgrade == Tank) return levels[Speed] >= MaxLevel && levels[StartHp] >= MaxLevel;
            if (upgrade == Rocket) return IsOpen(Tank, levels) && levels[Tank] >= MaxLevel;
            return true;
        }
    }

    /// <summary>Serverdagi profil. Matn ko'rinishida yuboriladi va telefonda saqlanadi.</summary>
    public sealed class ProfileState
    {
        public long Id;
        public string Name = string.Empty;
        public int Games;
        public int Wins;
        public int Coins;
        public int Gems;
        public int[] Levels = new int[Economy.UpgradeCount];
        public int Skins = Economy.FreeSkinMask;
        public long LastClaim;
        public int Rating = Economy.StartRating;
        public int QuestDay;
        public int QuestMask; // shu kuni olingan mukofotlar (bit-niqob)

        public bool Owns(int skin) => (Skins & (1 << skin)) != 0;

        public string ToText()
        {
            var text = new StringBuilder();
            text.Append(Id).Append('\n').Append(Name).Append('\n').Append(Games).Append('\n').Append(Wins)
                .Append('\n').Append(Coins).Append('\n').Append(Gems);
            for (int i = 0; i < Economy.FirstLevelCount; i++) text.Append('\n').Append(Levels[i]);
            text.Append('\n').Append(Skins).Append('\n').Append(LastClaim).Append('\n').Append(Rating)
                .Append('\n').Append(QuestDay).Append('\n').Append(QuestMask);
            for (int i = Economy.FirstLevelCount; i < Levels.Length; i++) text.Append('\n').Append(Levels[i]);
            return text.ToString();
        }

        /// <summary>Buzuq matnda null qaytaradi.</summary>
        public static ProfileState Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] lines = text.Split('\n');
            // eski (reytingsiz) saqlangan nusxa ham o'qiladi
            const int first = Economy.FirstLevelCount;
            if (lines.Length < 8 + first) return null;
            try
            {
                var state = new ProfileState
                {
                    Id = long.Parse(lines[0]),
                    Name = lines[1],
                    Games = int.Parse(lines[2]),
                    Wins = int.Parse(lines[3]),
                    Coins = int.Parse(lines[4]),
                    Gems = int.Parse(lines[5]),
                    Skins = int.Parse(lines[6 + first]),
                    LastClaim = long.Parse(lines[7 + first])
                };
                for (int i = 0; i < first; i++) state.Levels[i] = int.Parse(lines[6 + i]);
                if (lines.Length > 8 + first) state.Rating = int.Parse(lines[8 + first]);
                if (lines.Length > 10 + first)
                {
                    state.QuestDay = int.Parse(lines[9 + first]);
                    state.QuestMask = int.Parse(lines[10 + first]);
                }
                for (int i = first; i < Economy.UpgradeCount && lines.Length > 11 + i - first; i++)
                    state.Levels[i] = int.Parse(lines[11 + i - first]);
                return state;
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }
    }

    /// <summary>O'yinchining online o'yindagi kuchaytirishlari.</summary>
    public sealed class Loadout
    {
        private readonly int[] _levels;
        private readonly bool _allOpen;

        public Loadout(int[] levels, bool allOpen = false)
        {
            _levels = (int[])(levels ?? new int[Economy.UpgradeCount]).Clone();
            _allOpen = allOpen;
        }

        public int BonusHp => _levels[Economy.StartHp];
        public int CapacityBonus => _levels[Economy.Capacity] * Economy.CapacityStep;
        public float SpeedMultiplier => 1f + _levels[Economy.Speed] * Economy.SpeedStep;
        public bool CanUse(int upgrade) => _allOpen || Economy.IsOpen(upgrade, _levels);
        public int ExtraDamage(int upgrade) => _levels[upgrade];
    }
}
