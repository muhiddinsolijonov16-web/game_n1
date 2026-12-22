namespace Game.Core
{
    /// <summary>
    /// Xarita generatsiyasining barcha sozlamalari (oddiy C# klass, UnityEngine yo'q).
    /// Keyinroq View qismida ScriptableObject shu klassga aylantiriladi.
    /// Birliklar: "xarita birligi". Standart xarita 9 x 16 (portret).
    /// </summary>
    public sealed class MapGenConfig
    {
        /// <summary>Xarita kengligi.</summary>
        public double Width = 9.0;

        /// <summary>Xarita balandligi.</summary>
        public double Height = 16.0;

        /// <summary>Hudud sonining pastki chegarasi (shu son ham kiradi).</summary>
        public int MinTerritories = 8;

        /// <summary>Hudud sonining yuqori chegarasi (shu son ham kiradi).</summary>
        public int MaxTerritories = 12;

        /// <summary>0 dan katta bo'lsa, hudud soni aynan shu bo'ladi (Min/Max e'tiborga olinmaydi).</summary>
        public int ForcedTerritoryCount = 0;

        /// <summary>Nechta o'yinchi uchun boshlang'ich hudud tanlansin.</summary>
        public int PlayerCount = 2;

        /// <summary>Boshlang'ich nuqtalar xarita chetidan kamida shuncha uzoqda bo'ladi.</summary>
        public double EdgeMargin = 0.8;

        /// <summary>
        /// Nuqtalar orasidagi eng kam masofa = bu koeffitsiyent * ideal oraliq.
        /// Katta bo'lsa nuqtalar tekisroq tarqaladi.
        /// </summary>
        public double MinPointDistanceFactor = 0.75;

        /// <summary>Lloyd relaksatsiyasi necha marta takrorlansin (hududlar tekislanadi).</summary>
        public int LloydIterations = 3;

        /// <summary>Ikki hudud umumiy chegarasi shundan qisqa bo'lsa, ular qo'shni hisoblanmaydi.</summary>
        public double MinSharedEdgeLength = 0.7;

        /// <summary>Hudud maydoni o'rtachadan shu ulushdan kichik bo'lsa, xarita qayta yaratiladi.</summary>
        public double MinRegionAreaFactor = 0.4;

        /// <summary>Yaroqli xarita topish uchun eng ko'p urinish soni.</summary>
        public int MaxAttempts = 30;

        public MapGenConfig Clone()
        {
            return (MapGenConfig)MemberwiseClone();
        }

        /// <summary>Noto'g'ri qiymatlarni (manfiy, NaN, ...) xavfsiz qiymatlarga keltiradi.</summary>
        public void Sanitize()
        {
            if (!(Width >= 1.0)) Width = 1.0;
            if (!(Height >= 1.0)) Height = 1.0;

            if (MinTerritories < 2) MinTerritories = 2;
            if (MaxTerritories < MinTerritories) MaxTerritories = MinTerritories;
            if (ForcedTerritoryCount < 0) ForcedTerritoryCount = 0;
            if (ForcedTerritoryCount == 1) ForcedTerritoryCount = 2;
            if (ForcedTerritoryCount > 64) ForcedTerritoryCount = 64;
            if (MaxTerritories > 64) MaxTerritories = 64;
            if (MinTerritories > MaxTerritories) MinTerritories = MaxTerritories;

            if (PlayerCount < 1) PlayerCount = 1;

            double minSide = Width < Height ? Width : Height;
            double maxMargin = minSide * 0.25;
            if (!(EdgeMargin >= 0.0)) EdgeMargin = 0.0;
            if (EdgeMargin > maxMargin) EdgeMargin = maxMargin;

            if (!(MinPointDistanceFactor >= 0.0)) MinPointDistanceFactor = 0.0;
            if (MinPointDistanceFactor > 1.5) MinPointDistanceFactor = 1.5;

            if (LloydIterations < 0) LloydIterations = 0;
            if (LloydIterations > 50) LloydIterations = 50;

            if (!(MinSharedEdgeLength >= 0.0)) MinSharedEdgeLength = 0.0;

            if (!(MinRegionAreaFactor >= 0.0)) MinRegionAreaFactor = 0.0;
            if (MinRegionAreaFactor > 0.9) MinRegionAreaFactor = 0.9;

            if (MaxAttempts < 1) MaxAttempts = 1;
        }
    }
}