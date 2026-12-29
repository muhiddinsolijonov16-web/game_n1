using System;
using System.Text;

namespace Game.Core
{
    /// <summary>Narx va mukofotlar. Server ham, o'yin ham shu fayldan oladi.</summary>
    public static class Economy
    {
        // kuchaytirishlar tartibi: 0 tezlik, 1 jon, 2 tank, 3 raketa
        public const int Speed = 0, StartHp = 1, Tank = 2, Rocket = 3, UpgradeCount = 4;

        public const int MaxLevel = 5;
        public const float SpeedStep = 0.08f;
        public const int BaseDamage = 10;

        public const int FreeSkins = 4;
        public const int FreeSkinMask = 15; // 0-3 skinlar
        public const int MilitarySkin = 8;
        public static readonly int[] SkinPrices = { 0, 0, 0, 0, 200, 300, 500, 800, 50 };

        public const int OnlineWinReward = 20;

        public const int StartRating = 1000;
        public const int RatingK = 32;
        // bir juftlikning 24 soatdagi shuncha o'yini reyting va tanga beradi
        public const int RatedGamesPerPair = 3;

        public static int LevelReward(int level) => 10 + level * 2;

        /// <summary>Hozirgi darajadan keyingisiga o'tish narxi (tangada).</summary>
        public static int PriceOf(int upgrade, int level) =>
            (level + 1) * (upgrade == Rocket ? 100 : upgrade == Tank ? 60 : 30);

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

        public bool Owns(int skin) => (Skins & (1 << skin)) != 0;

        public string ToText()
        {
            var text = new StringBuilder();
            text.Append(Id).Append('\n').Append(Name).Append('\n').Append(Games).Append('\n').Append(Wins)
                .Append('\n').Append(Coins).Append('\n').Append(Gems);
            foreach (int level in Levels) text.Append('\n').Append(level);
            return text.Append('\n').Append(Skins).Append('\n').Append(LastClaim).Append('\n').Append(Rating).ToString();
        }

        /// <summary>Buzuq matnda null qaytaradi.</summary>
        public static ProfileState Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] lines = text.Split('\n');
            // eski (reytingsiz) saqlangan nusxa ham o'qiladi
            if (lines.Length < 8 + Economy.UpgradeCount) return null;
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
                    Skins = int.Parse(lines[6 + Economy.UpgradeCount]),
                    LastClaim = long.Parse(lines[7 + Economy.UpgradeCount])
                };
                for (int i = 0; i < Economy.UpgradeCount; i++) state.Levels[i] = int.Parse(lines[6 + i]);
                if (lines.Length > 8 + Economy.UpgradeCount) state.Rating = int.Parse(lines[8 + Economy.UpgradeCount]);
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
        public float SpeedMultiplier => 1f + _levels[Economy.Speed] * Economy.SpeedStep;
        public bool CanUse(int upgrade) => _allOpen || Economy.IsOpen(upgrade, _levels);
        public int ExtraDamage(int upgrade) => _levels[upgrade];
    }
}
