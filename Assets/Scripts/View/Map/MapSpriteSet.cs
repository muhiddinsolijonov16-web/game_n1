using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Xarita uchun kod bilan yaratiladigan sprite va teksturalar: oq kvadrat, yumshoq yorug'lik chizig'i, qal'a,
    /// yurak, 0-9 raqamlari, askar nuqtasi, nishon (kapsula), daraxt va yer teksturasi.
    /// Tashqi rasm kerak emas. Dispose() chaqirilganda hammasi yo'q qilinadi.
    /// </summary>
    public sealed class MapSpriteSet : System.IDisposable
    {
        private const int CastleTexSize = 64;
        private const int HeartTexSize = 64;
        private const int DigitCols = 5;
        private const int DigitRows = 7;
        private const int DigitPixelScale = 6;

        // 5x7 piksellik raqamlar (1 = bo'yalgan)
        private static readonly string[][] DigitBitmaps =
        {
            new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" }, // 0
            new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" }, // 1
            new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" }, // 2
            new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" }, // 3
            new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" }, // 4
            new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" }, // 5
            new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" }, // 6
            new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" }, // 7
            new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" }, // 8
            new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" }  // 9
        };

        private readonly List<Object> owned = new List<Object>();
        private readonly Sprite[] digits = new Sprite[10];

        public Sprite WhitePixel { get; private set; }
        public Sprite SoftLine { get; private set; }
        public Sprite Castle { get; private set; }
        public Sprite Heart { get; private set; }
        public Sprite Dot { get; private set; }
        public Sprite Pill { get; private set; }
        public Sprite Tree { get; private set; }
        public Texture2D TerrainTexture { get; private set; }

        /// <summary>Raqam kengligi / balandligi nisbati.</summary>
        public float DigitAspect { get; private set; }

        public MapSpriteSet(int terrainSeed)
        {
            DigitAspect = (float)(DigitCols * DigitPixelScale) / (DigitRows * DigitPixelScale);
            WhitePixel = CreateWhitePixel();
            SoftLine = CreateSoftLine();
            Castle = CreateCastle();
            Heart = CreateHeart();
            Dot = CreateDot();
            Pill = CreatePill();
            Tree = CreateTree();
            TerrainTexture = CreateTerrainTexture(terrainSeed);
            CreateDigits();
        }

        /// <summary>0-9 raqami sprite'i, noto'g'ri raqam uchun null.</summary>
        public Sprite GetDigit(int digit)
        {
            if (digit < 0 || digit > 9)
            {
                return null;
            }

            return digits[digit];
        }

        public void Dispose()
        {
            for (int i = 0; i < owned.Count; i++)
            {
                SafeDestroy(owned[i]);
            }

            owned.Clear();
            WhitePixel = null;
            SoftLine = null;
            Castle = null;
            Heart = null;
            Dot = null;
            Pill = null;
            Tree = null;
            TerrainTexture = null;
            for (int i = 0; i < digits.Length; i++)
            {
                digits[i] = null;
            }
        }

        /// <summary>O'yin rejimida Destroy, tahrirlovchida DestroyImmediate.</summary>
        internal static void SafeDestroy(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }

        // ---------------------------------------------------------------- yaratish

        private Sprite CreateWhitePixel()
        {
            const int size = 4;
            Color32[] px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = new Color32(255, 255, 255, 255);
            }

            return MakeSprite(px, size, size, size, FilterMode.Bilinear, "MapWhitePixel", Vector4.zero);
        }

        /// <summary>Vertikal bo'yicha markazda yorqin, chetlarga so'nadigan chiziq (neon yorug'lik uchun).</summary>
        private Sprite CreateSoftLine()
        {
            const int size = 64;
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                float d = Mathf.Abs(v * 2f - 1f);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.7f);
                byte alpha = (byte)Mathf.RoundToInt(a * 255f);
                for (int x = 0; x < size; x++)
                {
                    px[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            return MakeSprite(px, size, size, size, FilterMode.Bilinear, "MapSoftLine", Vector4.zero);
        }

        private Sprite CreateCastle()
        {
            int w = CastleTexSize;
            Color32[] px = new Color32[w * w]; // boshida to'liq shaffof

            Color32 white = new Color32(255, 255, 255, 255);
            Color32 shade = new Color32(205, 205, 212, 255);
            Color32 dark = new Color32(70, 70, 82, 255);

            // devor va minoralar
            FillRect(px, w, 12, 6, 51, 30, white);
            FillRect(px, w, 5, 6, 19, 44, white);
            FillRect(px, w, 44, 6, 58, 44, white);
            FillRect(px, w, 25, 6, 39, 52, white);

            // minora tepasidagi tishlar (merlon)
            ClearNotches(px, w, 5, 19, 44, 3, 4);
            ClearNotches(px, w, 44, 58, 44, 3, 4);
            ClearNotches(px, w, 25, 39, 52, 3, 4);

            // pastki poydevor chizig'i
            FillRect(px, w, 5, 6, 58, 9, shade);

            // darvoza (to'g'ri to'rtburchak + yarim doira)
            FillRect(px, w, 28, 6, 36, 20, dark);
            FillCircle(px, w, w, 32f, 20f, 4.6f, dark);

            // tor derazalar
            FillRect(px, w, 11, 28, 12, 36, dark);
            FillRect(px, w, 51, 28, 52, 36, dark);
            FillRect(px, w, 31, 38, 32, 46, dark);

            // bayroq
            FillRect(px, w, 32, 53, 32, 61, shade);
            FillRect(px, w, 33, 57, 40, 61, white);

            return MakeSprite(px, w, w, w, FilterMode.Bilinear, "MapCastle", Vector4.zero);
        }

        private Sprite CreateHeart()
        {
            int w = HeartTexSize;
            Color32[] px = new Color32[w * w];

            const int samples = 3;
            for (int py = 0; py < w; py++)
            {
                for (int pxl = 0; pxl < w; pxl++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float u = (pxl + (sx + 0.5f) / samples) / w;
                            float v = (py + (sy + 0.5f) / samples) / w;
                            float x = (u - 0.5f) * 2.6f;
                            float y = (v - 0.45f) * 2.6f;

                            float a = x * x + y * y - 1f;
                            float f = a * a * a - x * x * y * y * y;
                            if (f <= 0f)
                            {
                                inside++;
                            }
                        }
                    }

                    if (inside > 0)
                    {
                        byte alpha = (byte)Mathf.RoundToInt(255f * inside / (samples * samples));
                        px[py * w + pxl] = new Color32(255, 255, 255, alpha);
                    }
                }
            }

            return MakeSprite(px, w, w, w, FilterMode.Bilinear, "MapHeart", Vector4.zero);
        }

        /// <summary>Yumshoq chetli doira (askar nuqtasi uchun), 1 birlik.</summary>
        private Sprite CreateDot()
        {
            const int size = 32;
            Color32[] px = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.5f - 1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((radius - dist) / 1.5f + 0.5f);
                    if (a > 0f)
                    {
                        px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
            }

            return MakeSprite(px, size, size, size, FilterMode.Bilinear, "MapDot", Vector4.zero);
        }

        /// <summary>
        /// Kapsula (yumaloq uchli to'rtburchak), jon nishoni uchun. Sliced rejimda ishlatiladi:
        /// chap va o'ng 32 piksel yumaloq uchlar cho'zilmaydi, o'rtasi cho'ziladi.
        /// </summary>
        private Sprite CreatePill()
        {
            const int w = 128;
            const int h = 64;
            const float radius = 32f;
            Color32[] px = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, w - radius);
                    float cy = h * 0.5f;
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius - dist);
                    if (a > 0f)
                    {
                        px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
            }

            // pixelsPerUnit 150: tabiiy o'lcham taxminan 0.85 x 0.43 birlik
            return MakeSprite(px, w, h, 150f, FilterMode.Bilinear, "MapPill", new Vector4(32f, 0f, 32f, 0f));
        }

        /// <summary>Qarag'ay daraxti: 3 qavatli uchburchak va tana. Oq/kulrang, rang tashqaridan beriladi.</summary>
        private Sprite CreateTree()
        {
            const int w = 24;
            const int h = 32;
            Color32[] px = new Color32[w * h];

            Color32 trunk = new Color32(110, 110, 110, 255);
            Color32 darkTier = new Color32(200, 200, 200, 255);
            Color32 midTier = new Color32(230, 230, 230, 255);
            Color32 lightTier = new Color32(255, 255, 255, 255);

            FillRect(px, w, 11, 2, 12, 7, trunk);

            for (int tier = 0; tier < 3; tier++)
            {
                int baseY = 6 + tier * 6;
                float halfBase = 10.5f - tier * 2.6f;
                Color32 col = tier == 0 ? darkTier : (tier == 1 ? midTier : lightTier);

                for (int yy = 0; yy < 12; yy++)
                {
                    float hw = halfBase * (1f - yy / 12f);
                    int x0 = Mathf.FloorToInt(12f - hw);
                    int x1 = Mathf.CeilToInt(12f + hw) - 1;
                    FillRect(px, w, x0, baseY + yy, x1, baseY + yy, col);
                }
            }

            return MakeSprite(px, w, h, h, FilterMode.Bilinear, "MapTree", Vector4.zero);
        }

        /// <summary>
        /// Butun xaritani qoplaydigan yengil dog'li kulrang tekstura (0.75..1.0). Hudud rangiga ko'paytiriladi,
        /// shunda yer tekis emas, notekis ko'rinadi. Seed bir xil bo'lsa, tekstura ham bir xil.
        /// </summary>
        private Texture2D CreateTerrainTexture(int seed)
        {
            const int w = 128;
            const int h = 256;
            Color32[] px = new Color32[w * h];

            System.Random rng = new System.Random(seed);
            float ox = (float)rng.NextDouble() * 100f;
            float oy = (float)rng.NextDouble() * 100f;

            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float n1 = Mathf.PerlinNoise(ox + u * 4f, oy + v * 8f);
                    float n2 = Mathf.PerlinNoise(ox + u * 11f + 50f, oy + v * 22f + 50f);
                    float n3 = Mathf.PerlinNoise(ox + u * 27f + 120f, oy + v * 54f + 120f);
                    float n = n1 * 0.5f + n2 * 0.33f + n3 * 0.17f;
                    float g = Mathf.Clamp01(0.88f + (n - 0.5f) * 0.5f);
                    byte b = (byte)Mathf.RoundToInt(g * 255f);
                    px[y * w + x] = new Color32(b, b, b, 255);
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "MapTerrainTex";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);

            owned.Add(tex);
            return tex;
        }

        private void CreateDigits()
        {
            int texW = DigitCols * DigitPixelScale;
            int texH = DigitRows * DigitPixelScale;

            for (int d = 0; d < 10; d++)
            {
                Color32[] px = new Color32[texW * texH];
                string[] rows = DigitBitmaps[d];

                for (int r = 0; r < DigitRows; r++)
                {
                    string row = rows[r];
                    int texRowFromBottom = DigitRows - 1 - r;
                    for (int c = 0; c < DigitCols; c++)
                    {
                        if (row[c] != '1')
                        {
                            continue;
                        }

                        FillRect(
                            px,
                            texW,
                            c * DigitPixelScale,
                            texRowFromBottom * DigitPixelScale,
                            (c + 1) * DigitPixelScale - 1,
                            (texRowFromBottom + 1) * DigitPixelScale - 1,
                            new Color32(255, 255, 255, 255));
                    }
                }

                // pixelsPerUnit = balandlik, shuning uchun sprite balandligi 1 birlik
                digits[d] = MakeSprite(px, texW, texH, texH, FilterMode.Bilinear, "MapDigit" + d, Vector4.zero);
            }
        }

        private Sprite MakeSprite(
            Color32[] pixels, int width, int height, float pixelsPerUnit,
            FilterMode filter, string spriteName, Vector4 border)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.name = spriteName + "_Tex";
            tex.filterMode = filter;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect,
                border);
            sprite.name = spriteName;

            owned.Add(tex);
            owned.Add(sprite);
            return sprite;
        }

        // ---------------------------------------------------------------- piksel yordamchilari

        private static void FillRect(Color32[] px, int width, int x0, int y0, int x1, int y1, Color32 color)
        {
            int height = px.Length / width;
            x0 = Mathf.Clamp(x0, 0, width - 1);
            x1 = Mathf.Clamp(x1, 0, width - 1);
            y0 = Mathf.Clamp(y0, 0, height - 1);
            y1 = Mathf.Clamp(y1, 0, height - 1);

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    px[y * width + x] = color;
                }
            }
        }

        private static void FillCircle(Color32[] px, int width, int height, float cx, float cy, float radius, Color32 color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(cx + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(cy + radius));
            float rSqr = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= rSqr)
                    {
                        px[y * width + x] = color;
                    }
                }
            }
        }

        /// <summary>Minora tepasidan har ikkinchi bo'lakni kesib, tishlar hosil qiladi.</summary>
        private static void ClearNotches(Color32[] px, int width, int x0, int x1, int topY, int notchWidth, int notchHeight)
        {
            int height = px.Length / width;
            for (int x = x0; x <= x1; x++)
            {
                int segment = (x - x0) / notchWidth;
                if (segment % 2 != 1)
                {
                    continue;
                }

                for (int y = topY - notchHeight + 1; y <= topY; y++)
                {
                    if (x >= 0 && x < width && y >= 0 && y < height)
                    {
                        px[y * width + x] = new Color32(0, 0, 0, 0);
                    }
                }
            }
        }
    }
}