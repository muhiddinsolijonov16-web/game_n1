using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// To'g'ri chiziqli Voronoi xaritasini orolga o'xshatib deformatsiya qiladi:
    /// burchaklarni yumaloqlaydi va nuqtaning joyiga qarab shovqin (noise) bilan siljitadi.
    /// Siljitish faqat nuqta koordinatasiga bog'liq, shuning uchun qo'shni hududlarning umumiy chegarasi
    /// ikkala tomondan bir xil chiqadi va orada tirqish qolmaydi.
    /// </summary>
    public sealed class MapShapeWarp
    {
        private readonly Vector2 half;
        private readonly float amplitude;
        private readonly float frequency;
        private readonly float cornerRound;
        private readonly float coastBoost;
        private readonly float offsetX;
        private readonly float offsetY;

        public MapShapeWarp(Vector2 halfSize, int seed, float amplitude, float frequency, float cornerRound, float coastBoost)
        {
            half = new Vector2(Mathf.Max(0.01f, halfSize.x), Mathf.Max(0.01f, halfSize.y));
            this.amplitude = Mathf.Max(0f, amplitude);
            this.frequency = Mathf.Max(0.01f, frequency);
            this.cornerRound = Mathf.Clamp01(cornerRound);
            this.coastBoost = Mathf.Max(0f, coastBoost);

            System.Random rng = new System.Random(seed);
            offsetX = (float)rng.NextDouble() * 200f;
            offsetY = (float)rng.NextDouble() * 200f;
        }

        /// <summary>Markazlashtirilgan lokal koordinatadagi nuqtani deformatsiya qiladi.</summary>
        public Vector2 Apply(Vector2 p)
        {
            Vector2 q = new Vector2(p.x / half.x, p.y / half.y);

            // 1) burchaklarni yumaloqlash: markazdan uzoq nuqtalar markazga qarab tortiladi
            float excess = Mathf.Clamp01((q.magnitude - 1f) / (Mathf.Sqrt(2f) - 1f));
            float shrink = 1f - cornerRound * Smooth01(excess);
            Vector2 rounded = new Vector2(q.x * shrink * half.x, q.y * shrink * half.y);

            // 2) qirg'oqqa yaqin joyda shovqin kuchliroq
            float edge = Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y));
            float coast = Smooth01((edge - 0.7f) / 0.3f);
            float amp = amplitude * (1f + coastBoost * coast);

            // Perlin shovqini manfiy koordinatada ishonchsiz, shuning uchun musbat qilib siljitamiz
            float sx = p.x + half.x;
            float sy = p.y + half.y;
            Vector2 n1 = Noise2(sx, sy, frequency, 0f);
            Vector2 n2 = Noise2(sx, sy, frequency * 2.3f, 51.7f);
            Vector2 offset = (n1 + n2 * 0.4f) * amp;

            return rounded + offset;
        }

        /// <summary>
        /// Ko'pburchak tomonlarini bo'laklarga bo'ladi. Bo'linish nuqtalari tomonning yo'nalishiga bog'liq emas,
        /// shuning uchun qo'shni hududlar bir xil nuqtalarni oladi.
        /// </summary>
        public static Vector2[] SubdividePolygon(IList<Vector2> polygon, float segmentLength)
        {
            List<Vector2> result = new List<Vector2>();
            if (polygon == null || polygon.Count == 0)
            {
                return result.ToArray();
            }

            float seg = Mathf.Max(0.05f, segmentLength);
            int n = polygon.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % n];
                result.Add(a);
                AddInteriorPoints(result, a, b, seg);
            }

            return result.ToArray();
        }

        // ------------------------------------------------------------ helpers

        private static void AddInteriorPoints(List<Vector2> list, Vector2 a, Vector2 b, float segmentLength)
        {
            bool flip = IsGreater(a, b);
            Vector2 p = flip ? b : a;
            Vector2 q = flip ? a : b;

            int count = Mathf.Max(1, Mathf.RoundToInt((q - p).magnitude / segmentLength));
            if (count <= 1)
            {
                return;
            }

            if (!flip)
            {
                for (int k = 1; k < count; k++)
                {
                    list.Add(Vector2.Lerp(p, q, k / (float)count));
                }
            }
            else
            {
                for (int k = count - 1; k >= 1; k--)
                {
                    list.Add(Vector2.Lerp(p, q, k / (float)count));
                }
            }
        }

        private static bool IsGreater(Vector2 a, Vector2 b)
        {
            int ax = Mathf.RoundToInt(a.x * 1000f);
            int bx = Mathf.RoundToInt(b.x * 1000f);
            if (ax != bx)
            {
                return ax > bx;
            }

            return Mathf.RoundToInt(a.y * 1000f) > Mathf.RoundToInt(b.y * 1000f);
        }

        private Vector2 Noise2(float x, float y, float freq, float salt)
        {
            float nx = Mathf.PerlinNoise(x * freq + offsetX + salt, y * freq + offsetY + salt) - 0.5f;
            float ny = Mathf.PerlinNoise(x * freq + offsetX + salt + 37.1f, y * freq + offsetY + salt + 11.7f) - 0.5f;
            return new Vector2(nx, ny) * 2f;
        }

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}