using UnityEngine;

namespace Game.View
{
    /// <summary>Rasm fayllarisiz oddiy shakllar yasaydi.</summary>
    public static class SpriteFactory
    {
        private const int Size = 64;

        /// <summary>Oq doira (diametri 1 birlik).</summary>
        public static Sprite Circle()
        {
            return Build(true);
        }

        /// <summary>Oq kvadrat (tomoni 1 birlik).</summary>
        public static Sprite Square()
        {
            return Build(false);
        }

        /// <summary>Tekstura chizib, undan sprite yaratadi.</summary>
        private static Sprite Build(bool round)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            float radius = Size / 2f;
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float alpha = round ? Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy)) : 1f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }
}
