using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>O'yinning to'liq holati. Id lar ro'yxatdagi indeksga teng.</summary>
    public sealed class GameState
    {
        public List<Player> Players { get; } = new List<Player>();
        public List<Territory> Territories { get; } = new List<Territory>();
        public List<SoldierInTransit> Soldiers { get; } = new List<SoldierInTransit>();
        public int Tick { get; set; }

        /// <summary>Ikki hududni o'zaro qo'shni qiladi.</summary>
        public void Connect(int a, int b)
        {
            if (a == b || !IsValidTerritory(a) || !IsValidTerritory(b)) return;
            if (!Territories[a].IsNeighbor(b)) Territories[a].Neighbors.Add(b);
            if (!Territories[b].IsNeighbor(a)) Territories[b].Neighbors.Add(a);
        }

        /// <summary>Hudud raqami to'g'riligini tekshiradi.</summary>
        public bool IsValidTerritory(int id)
        {
            return id >= 0 && id < Territories.Count;
        }

        /// <summary>O'yinchi raqami to'g'riligini tekshiradi.</summary>
        public bool IsValidPlayer(int id)
        {
            return id >= 0 && id < Players.Count;
        }
    }
}