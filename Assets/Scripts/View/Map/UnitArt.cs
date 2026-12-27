using UnityEngine;

namespace Game.View
{
    /// <summary>Askar rasmlarini Resources/Units papkasidan yuklaydi.</summary>
    public static class UnitArt
    {
        private static readonly Sprite[] soldiers = new Sprite[5];

        public const int WalkFrames = 4;

        private static readonly Sprite[][] walk = new Sprite[20][];

        /// <summary>
        /// Yurish kadrlari (bitta rasmda yonma-yon 4 ta). back = orqadan ko'rinish
        /// (Units/walkback_N); u bo'lmasa oldidan ko'rinish ishlatiladi. Topilmasa null.
        /// </summary>
        public static Sprite[] Walk(int owner, bool back)
        {
            owner = PlayerProfile.ColorIndexOf(owner);
            string who = owner >= 0 && owner <= 8 ? owner.ToString() : "neutral";
            int index = (owner >= 0 && owner <= 8 ? owner + 1 : 0) + (back ? 10 : 0);
            if (walk[index] == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Units/" + (back ? "walkback_" : "walk_") + who);
                if (texture == null)
                {
                    return back ? LoadFront(who, index - 10) : null;
                }

                walk[index] = Cut(texture);
            }

            return walk[index];
        }

        // orqadan ko'rinish bo'lmasa, oldidan ko'rinish
        private static Sprite[] LoadFront(string who, int index)
        {
            if (walk[index] == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Units/walk_" + who);
                if (texture != null) walk[index] = Cut(texture);
            }

            return walk[index];
        }

        private static Sprite[] Cut(Texture2D texture)
        {
            float width = texture.width / (float)WalkFrames;
            var frames = new Sprite[WalkFrames];
            for (int i = 0; i < WalkFrames; i++)
            {
                frames[i] = Sprite.Create(
                    texture, new Rect(i * width, 0f, width, texture.height),
                    new Vector2(0.5f, 0.05f), texture.height);
            }

            return frames;
        }

        /// <summary>-1 = neytral, 0-3 = o'yinchilar. Rasm topilmasa null. Sprite balandligi 1 birlik.</summary>
        public static Sprite Soldier(int owner)
        {
            int index = owner >= 0 && owner <= 3 ? owner + 1 : 0;
            if (soldiers[index] == null)
            {
                string file = index == 0 ? "Units/soldier_neutral" : "Units/soldier_" + (index - 1);
                Texture2D texture = Resources.Load<Texture2D>(file);
                if (texture != null)
                {
                    // tayanch nuqtasi oyoq ostida
                    soldiers[index] = Sprite.Create(
                        texture, new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.08f), texture.height);
                }
            }

            return soldiers[index];
        }
    }
}