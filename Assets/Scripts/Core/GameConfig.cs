namespace Game.Core
{
    /// <summary>O'yinning barcha sozlanadigan sonlari.</summary>
    public sealed class GameConfig
    {
        public int TicksPerSecond = 20;
        public float MatchSeconds = 180f;
        public float SpawnIntervalSeconds = 2f;
        public float TravelSeconds = 1.5f;
        public int SoldiersPerSend = 1;
        public int StartHp = 3;
        public int NeutralHp = 2;
        public int MaxHp = 5;
        public int CapturedHp = 2;
    }
}