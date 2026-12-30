namespace Game.Core
{
    /// <summary>Bitta o'yinchi (odam yoki bot). Askarlar o'yinchida emas, qal'alarning jonida saqlanadi.</summary>
    public sealed class Player
    {
        public int Id { get; }
        public bool IsBot { get; }
        public bool IsEliminated { get; set; }

        /// <summary>Qal'a sig'imiga laboratoriyadan qo'shimcha (bot va neytralda 0).</summary>
        public int CapacityBonus { get; set; }

        /// <summary>Yangi o'yinchi yaratadi.</summary>
        public Player(int id, bool isBot)
        {
            Id = id;
            IsBot = isBot;
        }
    }
}