using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Xaritadagi bitta hudud va undagi qal'a.</summary>
    public sealed class Territory
    {
        public const int Neutral = -1;

        public int Id { get; }
        public float X { get; }
        public float Y { get; }
        public int OwnerId { get; set; }
        public int Hp { get; set; }
        public List<int> Neighbors { get; } = new List<int>();

        /// <summary>Yangi hudud yaratadi.</summary>
        public Territory(int id, float x, float y, int ownerId, int hp)
        {
            Id = id;
            X = x;
            Y = y;
            OwnerId = ownerId;
            Hp = hp;
        }

        /// <summary>Berilgan hudud qo'shni ekanini tekshiradi.</summary>
        public bool IsNeighbor(int territoryId)
        {
            return Neighbors.Contains(territoryId);
        }
    }
}
