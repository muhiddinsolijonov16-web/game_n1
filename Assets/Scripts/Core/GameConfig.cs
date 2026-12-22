namespace Game.Core
{
    /// <summary>O'yinning barcha sozlanadigan sonlari.</summary>
    public sealed class GameConfig
    {
        public int TicksPerSecond = 20;
        public float MatchSeconds = 180f;

        /// <summary>Har bir o'yinchi qal'asi shuncha soniyada +1 jon (askar) chiqaradi.</summary>
        public float SpawnIntervalSeconds = 2f;

        public float TravelSeconds = 1.5f;
        public int StartHp = 3;
        public int NeutralHp = 2;

        /// <summary>Qal'adagi jonning eng katta qiymati. To'lganda yangi askar chiqmaydi.</summary>
        public int MaxHp = 20;

        public int CapturedHp = 2;

        /// <summary>Askar yuborilganda qal'ada kamida shuncha jon qoladi (qolgani yuboriladi). Kamida 1.</summary>
        public int KeepHp = 1;

        /// <summary>
        /// Askar tezligi (xarita birligi / soniya). 0 bo'lsa, yo'l vaqti masofaga qaramay TravelSeconds ga teng.
        /// Musbat bo'lsa, yo'l vaqti = masofa / tezlik.
        /// </summary>
        public float SoldierSpeed = 0f;

        /// <summary>
        /// Ketma-ket chiqayotgan askarlar orasidagi masofa (xarita birligi). Faqat SoldierSpeed musbat bo'lganda ishlaydi.
        /// 0 bo'lsa, hamma askar bir vaqtda chiqadi.
        /// </summary>
        public float SendGapDistance = 0f;
    }
}