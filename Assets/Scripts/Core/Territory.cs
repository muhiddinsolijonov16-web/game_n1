using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>Xaritadagi bitta hudud va undagi qal'a. Qal'aning joni = undagi askarlar soni.</summary>
    public sealed class Territory
    {
        public const int Neutral = -1;

        public int Id { get; }
        public float X { get; }
        public float Y { get; }
        public int OwnerId { get; set; }
        public int Hp { get; set; }

        /// <summary>Qal'a yangi askar chiqarishigacha o'tgan qadamlar (har qal'aning o'z taymeri).</summary>
        public int SpawnTicks { get; set; }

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