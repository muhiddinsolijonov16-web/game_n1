using System;

namespace Game.Core
{
    /// <summary>
    /// O'zimizning deterministik tasodifiy son generatori (SplitMix64 algoritmi).
    /// System.Random ishlatilmaydi: u platformaga va versiyaga qarab turli son berishi mumkin.
    /// Bir xil seed har doim, har qanday qurilmada (telefon, server) bir xil ketma-ketlik beradi.
    /// </summary>
    public sealed class SeededRandom
    {
        private ulong _state;

        public SeededRandom(int seed)
        {
            unchecked
            {
                _state = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL;
            }

            // Birinchi qiymatni tashlab yuboramiz: kichik seed'lar ham yaxshi aralashsin.
            NextUInt64();
        }

        /// <summary>0 dan ulong.MaxValue gacha bo'lgan keyingi son.</summary>
        public ulong NextUInt64()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>[0, 1) oralig'idagi son (1 kirmaydi).</summary>
        public double NextDouble()
        {
            // Yuqori 53 bit -> double mantissasi aniq to'ladi.
            return (NextUInt64() >> 11) * (1.0 / 9007199254740992.0);
        }

        /// <summary>[min, max) oralig'idagi son.</summary>
        public double NextDouble(double min, double max)
        {
            return min + (max - min) * NextDouble();
        }

        /// <summary>[minInclusive, maxExclusive) oralig'idagi butun son. max &lt;= min bo'lsa min qaytadi.</summary>
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }

            ulong range = (ulong)((long)maxExclusive - (long)minInclusive);
            long offset = (long)(NextUInt64() % range);
            return (int)((long)minInclusive + offset);
        }
    }
}