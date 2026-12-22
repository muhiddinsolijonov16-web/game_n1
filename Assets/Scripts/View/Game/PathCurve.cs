using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Ikki qal'a orasidagi egri yo'l (kvadratik Bezye). Yo'nalishga qarab bir tomonga egiladi,
    /// shuning uchun A dan B ga va B dan A ga ketayotgan askarlar yonma-yon alohida yo'ldan yuradi.
    /// Askarlar ham, strelka ham shu yo'lni ishlatadi.
    /// </summary>
    public static class PathCurve
    {
        /// <summary>t (0..1) bo'yicha yo'ldagi nuqta. curvature = egilish (masofaga nisbatan).</summary>
        public static Vector2 Evaluate(Vector2 a, Vector2 b, float t, float curvature)
        {
            t = Mathf.Clamp01(t);
            Vector2 control = ControlPoint(a, b, curvature);
            float u = 1f - t;
            return u * u * a + 2f * u * t * control + t * t * b;
        }

        /// <summary>t nuqtadagi yo'nalish (normallashtirilgan). Nuqtalar bir xil bo'lsa Vector2.right.</summary>
        public static Vector2 Tangent(Vector2 a, Vector2 b, float t, float curvature)
        {
            t = Mathf.Clamp01(t);
            Vector2 control = ControlPoint(a, b, curvature);
            Vector2 d = 2f * (1f - t) * (control - a) + 2f * t * (b - control);
            if (d.sqrMagnitude < 1e-8f)
            {
                return Vector2.right;
            }

            return d.normalized;
        }

        /// <summary>Yo'ldan chapga qaragan perpendikulyar birlik vektor (askar siljishi uchun).</summary>
        public static Vector2 Side(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f)
            {
                return Vector2.up;
            }

            return new Vector2(-d.y, d.x) / len;
        }

        private static Vector2 ControlPoint(Vector2 a, Vector2 b, float curvature)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f)
            {
                return a;
            }

            Vector2 perp = new Vector2(-d.y, d.x) / len;
            return (a + b) * 0.5f + perp * (len * curvature);
        }
    }
}