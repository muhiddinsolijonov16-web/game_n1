using System.Collections.Generic;
using Game.Core;

namespace Game.View
{
    /// <summary>
    /// Askar qal'aga yetib borganda "zarba" ovozini chaladi.
    /// Offline va online o'yinda bir xil ishlaydi: ro'yxatdan yo'qolgan askarlarni kuzatadi.
    /// </summary>
    internal sealed class ArrivalSound
    {
        // online'da holat har bir necha qadamda keladi, shuning uchun kichik zaxira kerak
        private const int ArriveMarginTicks = 4;

        private HashSet<SoldierInTransit> tracked = new HashSet<SoldierInTransit>();
        private HashSet<SoldierInTransit> current = new HashSet<SoldierInTransit>();
        private GameSimulation source;

        /// <summary>Har kadrda chaqiriladi.</summary>
        public void Update(GameSimulation simulation)
        {
            // yangi o'yin boshlansa, eski askarlar unutiladi
            if (source != simulation)
            {
                source = simulation;
                tracked.Clear();
            }

            current.Clear();
            foreach (SoldierInTransit soldier in simulation.State.Soldiers) current.Add(soldier);

            foreach (SoldierInTransit soldier in tracked)
            {
                if (current.Contains(soldier) || soldier.TotalTicks - soldier.ElapsedTicks > ArriveMarginTicks) continue;

                GameAudio.Play("hit"); // ustma-ust tushishni GameAudio o'zi cheklaydi
                break;
            }

            HashSet<SoldierInTransit> swap = tracked;
            tracked = current;
            current = swap;
        }
    }
}
