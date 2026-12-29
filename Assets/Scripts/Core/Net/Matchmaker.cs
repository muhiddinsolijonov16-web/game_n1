using System;
using System.Collections.Generic;

namespace Game.Core.Net
{
    /// <summary>
    /// Reytingi yaqin raqiblarni tanlaydi. Kutish uzaygan sari qidiruv doirasi kengayadi,
    /// shuning uchun o'yinchi kam bo'lsa ham raqib topiladi.
    /// </summary>
    public static class Matchmaker
    {
        public const int StartWindow = 100;     // boshida reyting farqi shundan oshmaydi
        public const int WindowPerSecond = 20;  // har soniyada doira shuncha kengayadi

        public static int WindowOf(double waitSeconds) =>
            StartWindow + (int)(WindowPerSecond * Math.Max(0.0, waitSeconds));

        /// <summary>
        /// ratings va waits navbat tartibida (birinchisi eng uzoq kutgan).
        /// O'yin tuzish mumkin bo'lsa tanlanganlarning tartib raqamlari, aks holda null.
        /// </summary>
        public static int[] Find(IList<int> ratings, IList<double> waits, int size)
        {
            if (ratings.Count < size) return null;
            for (int anchor = 0; anchor < ratings.Count; anchor++)
            {
                int window = WindowOf(waits[anchor]);
                var close = new List<int>();
                for (int i = 0; i < ratings.Count; i++)
                    if (i != anchor && Math.Abs(ratings[i] - ratings[anchor]) <= window) close.Add(i);
                if (close.Count < size - 1) continue;

                // eng yaqin reytinglilar; teng bo'lsa uzoqroq kutgani
                close.Sort((a, b) =>
                {
                    int byRating = Math.Abs(ratings[a] - ratings[anchor]).CompareTo(Math.Abs(ratings[b] - ratings[anchor]));
                    return byRating != 0 ? byRating : a.CompareTo(b);
                });
                var chosen = new int[size];
                chosen[0] = anchor;
                for (int i = 1; i < size; i++) chosen[i] = close[i - 1];
                return chosen;
            }
            return null;
        }
    }
}
