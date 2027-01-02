using System;

namespace Game.View
{
    /// <summary>
    /// Jon nishoni rasmlari: silliq raqam, hajmli yurak, yumaloq to'rtburchak va yumshoq nur.
    /// Piksellar RGBA, qatorlar pastdan yuqoriga. Unity'ga bog'liq emas.
    /// </summary>
    public static class BadgeArt
    {
        public const int DigitWidth = 96, DigitHeight = 128, HeartSize = 192, PanelSize = 160, GlowSize = 128;

        // raqam chiziqlari: x,y juftliklari (0..1, y yuqoriga); '|' yangi chiziqni bildiradi
        private static readonly string[] Strokes =
        {
            "50,100 38,98 28,93 18,85 11,75 7,63 5,50 7,37 11,25 18,15 28,7 38,2 50,0 62,2 72,7 82,15 89,25 93,37 95,50 93,63 89,75 82,85 73,93 62,98 50,100",
            "20,78 58,100 58,0",
            "8,78 22,95 50,100 78,95 92,78 90,62 75,46 5,0 97,0",
            "10,90 35,100 70,98 90,82 88,66 68,54 40,52|68,54 92,40 94,18 75,3 40,0 8,10",
            "70,0 70,100 3,30 98,30",
            "88,100 14,100 10,54 45,64 75,60 94,42 94,22 75,4 45,0 8,8",
            "80,96 50,100 22,86 7,55 7,28 22,7 50,0 80,8 94,28 90,46 72,60 48,62 20,52 8,36",
            "5,100 95,100 40,0",
            "50,54 22,62 12,78 22,94 50,100 78,94 88,78 78,62 50,54 18,44 6,26 18,8 50,0 82,8 94,26 82,44 50,54",
            "20,4 50,0 78,14 93,45 93,72 78,93 50,100 20,92 6,72 10,54 28,40 52,38 80,48 92,64"
        };

        public static byte[] Digit(int digit)
        {
            const float left = 22f, bottom = 20f, width = 52f, height = 88f;
            const float stroke = 9.5f, outline = 8f;
            var px = new byte[DigitWidth * DigitHeight * 4];
            string[] lines = Strokes[digit].Split('|');
            for (int y = 0; y < DigitHeight; y++)
                for (int x = 0; x < DigitWidth; x++)
                {
                    float best = float.MaxValue;
                    foreach (string line in lines)
                    {
                        string[] points = line.Split(' ');
                        for (int i = 0; i + 1 < points.Length; i++)
                        {
                            string[] a = points[i].Split(','), b = points[i + 1].Split(',');
                            float ax = left + int.Parse(a[0]) * 0.01f * width, ay = bottom + int.Parse(a[1]) * 0.01f * height;
                            float bx = left + int.Parse(b[0]) * 0.01f * width, by = bottom + int.Parse(b[1]) * 0.01f * height;
                            float dx = bx - ax, dy = by - ay;
                            float t = Clamp((((x + 0.5f - ax) * dx) + ((y + 0.5f - ay) * dy)) / Math.Max(0.001f, dx * dx + dy * dy));
                            float ex = x + 0.5f - ax - dx * t, ey = y + 0.5f - ay - dy * t;
                            best = Math.Min(best, (float)Math.Sqrt(ex * ex + ey * ey));
                        }
                    }
                    float fill = Clamp(stroke - best + 0.5f);
                    float all = Clamp(stroke + outline - best + 0.5f);
                    // oq raqam, atrofida to'q hoshiya
                    Set(px, y * DigitWidth + x, 0.04f + 0.96f * fill, 0.07f + 0.93f * fill, 0.14f + 0.86f * fill, all);
                }
            return px;
        }

        public static byte[] Heart()
        {
            var px = new byte[HeartSize * HeartSize * 4];
            for (int y = 0; y < HeartSize; y++)
                for (int x = 0; x < HeartSize; x++)
                {
                    int outer = 0, inner = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float u = (x + (sx + 0.5f) / 3f) / HeartSize, v = (y + (sy + 0.5f) / 3f) / HeartSize;
                            if (InHeart(u, v, 2.55f)) outer++;
                            if (InHeart(u, v, 2.95f)) inner++;
                        }
                    float h = (float)y / HeartSize;
                    // pastdan yuqoriga yorishadi, chap tepada yaltiroq dog'
                    float light = 0.66f + 0.34f * Clamp((h - 0.15f) / 0.65f);
                    float gx = ((float)x / HeartSize - 0.33f) / 0.11f, gy = (h - 0.66f) / 0.08f;
                    float gloss = Clamp(1f - (gx * gx + gy * gy));
                    light = light + (1f - light) * gloss;
                    float edge = inner / 9f;
                    float tone = 0.35f + (light - 0.35f) * edge;
                    Set(px, y * HeartSize + x, tone, tone, tone, outer / 9f);
                }
            return px;
        }

        /// <summary>Yumaloq burchakli to'rtburchak (Sliced uchun, burchak radiusi 72 piksel).</summary>
        public static byte[] Panel()
        {
            const float radius = 72f;
            var px = new byte[PanelSize * PanelSize * 4];
            for (int y = 0; y < PanelSize; y++)
                for (int x = 0; x < PanelSize; x++)
                {
                    float dx = x + 0.5f - Math.Max(radius, Math.Min(PanelSize - radius, x + 0.5f));
                    float dy = y + 0.5f - Math.Max(radius, Math.Min(PanelSize - radius, y + 0.5f));
                    float a = Clamp(radius - (float)Math.Sqrt(dx * dx + dy * dy) + 0.5f);
                    Set(px, y * PanelSize + x, 1f, 1f, 1f, a);
                }
            return px;
        }

        /// <summary>Markazdan chetga so'nadigan yumshoq nur.</summary>
        public static byte[] Glow()
        {
            var px = new byte[GlowSize * GlowSize * 4];
            for (int y = 0; y < GlowSize; y++)
                for (int x = 0; x < GlowSize; x++)
                {
                    float dx = (x + 0.5f) / GlowSize * 2f - 1f, dy = (y + 0.5f) / GlowSize * 2f - 1f;
                    float a = Clamp(1f - (float)Math.Sqrt(dx * dx + dy * dy));
                    Set(px, y * GlowSize + x, 1f, 1f, 1f, a * a * (3f - 2f * a));
                }
            return px;
        }

        private static bool InHeart(float u, float v, float scale)
        {
            float x = (u - 0.5f) * scale, y = (v - 0.46f) * scale;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        }

        private static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static void Set(byte[] px, int index, float r, float g, float b, float a)
        {
            px[index * 4] = (byte)(Clamp(r) * 255f + 0.5f);
            px[index * 4 + 1] = (byte)(Clamp(g) * 255f + 0.5f);
            px[index * 4 + 2] = (byte)(Clamp(b) * 255f + 0.5f);
            px[index * 4 + 3] = (byte)(Clamp(a) * 255f + 0.5f);
        }
    }
}
