using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Ko'pburchak yordamchilari: ichkariga/tashqariga siljitish, yuza, o'rtacha nuqta, nuqta ichida yotishini tekshirish.
    /// Faqat Vector2 bilan ishlaydi, Core'ga bog'liq emas.
    /// </summary>
    public static class PolygonOffset
    {
        private const float DuplicateEpsilon = 1e-4f;

        /// <summary>Ishorali yuza: soat strelkasiga teskari (CCW) bo'lsa musbat.</summary>
        public static float SignedArea(IList<Vector2> polygon)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return 0f;
            }

            float sum = 0f;
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[(i + 1) % polygon.Count];
                sum += a.x * b.y - b.x * a.y;
            }

            return sum * 0.5f;
        }

        /// <summary>Uchlarning o'rtachasi.</summary>
        public static Vector2 Average(IList<Vector2> polygon)
        {
            if (polygon == null || polygon.Count == 0)
            {
                return Vector2.zero;
            }

            Vector2 sum = Vector2.zero;
            for (int i = 0; i < polygon.Count; i++)
            {
                sum += polygon[i];
            }

            return sum / polygon.Count;
        }

        /// <summary>Takroriy nuqtalarni olib tashlaydi va yo'nalishni CCW qiladi.</summary>
        public static Vector2[] Normalize(IList<Vector2> polygon)
        {
            List<Vector2> result = new List<Vector2>();
            if (polygon == null)
            {
                return result.ToArray();
            }

            float epsSqr = DuplicateEpsilon * DuplicateEpsilon;
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector2 p = polygon[i];
                if (result.Count == 0 || (p - result[result.Count - 1]).sqrMagnitude > epsSqr)
                {
                    result.Add(p);
                }
            }

            while (result.Count > 1 && (result[0] - result[result.Count - 1]).sqrMagnitude <= epsSqr)
            {
                result.RemoveAt(result.Count - 1);
            }

            if (result.Count >= 3 && SignedArea(result) < 0f)
            {
                result.Reverse();
            }

            return result.ToArray();
        }

        /// <summary>Nuqta ko'pburchak ichida yotadimi (ray casting).</summary>
        public static bool Contains(IList<Vector2> polygon, Vector2 point)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return false;
            }

            bool inside = false;
            for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                bool crosses = (a.y > point.y) != (b.y > point.y);
                if (crosses && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        /// <summary>Ko'pburchakni distance qadar tashqariga kengaytiradi (qirg'oq suvi, ko'pik uchun).</summary>
        public static Vector2[] Expand(IList<Vector2> polygon, float distance, float maxMiterFactor)
        {
            return Inset(polygon, -Mathf.Abs(distance), maxMiterFactor);
        }

        /// <summary>
        /// Ko'pburchakni siljitadi (miter usuli): distance musbat bo'lsa ichkariga, manfiy bo'lsa tashqariga.
        /// maxMiterFactor o'tkir burchaklarda uchning haddan tashqari uzoqqa ketib qolishini cheklaydi.
        /// Ichkariga siljitish buzilsa (juda kichik hudud), markazga qarab kichraytirilgan nusxa qaytariladi.
        /// </summary>
        public static Vector2[] Inset(IList<Vector2> polygon, float distance, float maxMiterFactor)
        {
            Vector2[] clean = Normalize(polygon);
            int n = clean.Length;
            if (n < 3 || Mathf.Abs(distance) < 1e-6f)
            {
                return clean;
            }

            Vector2[] normals = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = clean[(i + 1) % n] - clean[i];
                dir.Normalize();
                normals[i] = new Vector2(-dir.y, dir.x); // CCW uchun ichkariga qaragan normal
            }

            float maxLength = Mathf.Abs(distance) * Mathf.Max(1f, maxMiterFactor);
            Vector2[] result = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 nPrev = normals[(i - 1 + n) % n];
                Vector2 nCur = normals[i];
                float denom = 1f + Vector2.Dot(nPrev, nCur);

                Vector2 offset;
                if (denom < 1e-3f)
                {
                    offset = nCur * distance;
                }
                else
                {
                    offset = (nPrev + nCur) / denom * distance;
                    if (offset.magnitude > maxLength)
                    {
                        offset = offset.normalized * maxLength;
                    }
                }

                result[i] = clean[i] + offset;
            }

            if (distance > 0f)
            {
                float originalArea = SignedArea(clean);
                float newArea = SignedArea(result);
                if (newArea <= originalArea * 0.05f)
                {
                    Vector2 center = Average(clean);
                    for (int i = 0; i < n; i++)
                    {
                        result[i] = center + (clean[i] - center) * 0.7f;
                    }
                }
            }

            return result;
        }
    }
}