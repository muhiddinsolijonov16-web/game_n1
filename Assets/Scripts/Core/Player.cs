namespace Game.Core
{
    /// <summary>Bitta o'yinchi (odam yoki bot).</summary>
    public sealed class Player
    {
        public int Id { get; }
        public bool IsBot { get; }
        public int Soldiers { get; set; }
        public int SpawnTicks { get; set; }
        public bool IsEliminated { get; set; }

        /// <summary>Yangi o'yinchi yaratadi.</summary>
        public Player(int id, bool isBot)
        {
            Id = id;
            IsBot = isBot;
        }
    }
}
