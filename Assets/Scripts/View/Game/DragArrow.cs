using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Sudrash paytida chiqadigan strelka: egri chiziq (bo'laklardan) va uchidagi uchburchak.
    /// Kod bilan yaratilgan sprite'lardan foydalanadi.
    /// </summary>
    public sealed class DragArrow : System.IDisposable
    {
        private const int SegmentCount = 20;

        private readonly GameObject root;
        private readonly SpriteRenderer[] segments = new SpriteRenderer[SegmentCount];
        private readonly SpriteRenderer head;
        private readonly Texture2D lineTexture;
        private readonly Texture2D headTexture;
        private readonly Sprite lineSprite;
        private readonly Sprite headSprite;
        private readonly float thickness;
        private readonly float headSize;

        public DragArrow(Transform parent, float lineThickness, float arrowHeadSize, int sortingOrder)
        {
            thickness = Mathf.Max(0.01f, lineThickness);
            headSize = Mathf.Max(0.05f, arrowHeadSize);

            root = new GameObject("Strelka");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            lineTexture = CreateLineTexture();
            lineSprite = Sprite.Create(
                lineTexture, new Rect(0f, 0f, lineTexture.width, lineTexture.height),
                new Vector2(0.5f, 0.5f), lineTexture.width);
            lineSprite.name = "StrelkaChiziq";

            headTexture = CreateHeadTexture();
            headSprite = Sprite.Create(
                headTexture, new Rect(0f, 0f, headTexture.width, headTexture.height),
                new Vector2(0.5f, 0.5f), headTexture.width);
            headSprite.name = "StrelkaUch";

            for (int i = 0; i < SegmentCount; i++)
            {
                GameObject go = new GameObject("Bo'lak_" + i);
                go.transform.SetParent(root.transform, false);
                SpriteRenderer r = go.AddComponent<SpriteRenderer>();
                r.sprite = lineSprite;
                r.sortingOrder = sortingOrder;
                segments[i] = r;
            }

            GameObject headGo = new GameObject("Uch");
            headGo.transform.SetParent(root.transform, false);
            head = headGo.AddComponent<SpriteRenderer>();
            head.sprite = headSprite;
            head.sortingOrder = sortingOrder + 1;

            root.SetActive(false);
        }

        public bool IsVisible
        {
            get { return root != null && root.activeSelf; }
        }

        /// <summary>Strelkani from dan to gacha ko'rsatadi. curvature 0 bo'lsa to'g'ri chiziq.</summary>
        public void Show(Vector2 from, Vector2 to, Color color, float curvature)
        {
            if (root == null)
            {
                return;
            }

            root.SetActive(true);

            Vector2 previous = PathCurve.Evaluate(from, to, 0f, curvature);
            for (int i = 0; i < SegmentCount; i++)
            {
                Vector2 next = PathCurve.Evaluate(from, to, (i + 1) / (float)SegmentCount, curvature);
                Vector2 d = next - previous;
                float len = d.magnitude;

                SpriteRenderer r = segments[i];
                if (len < 1e-4f)
                {
                    r.enabled = false;
                }
                else
                {
                    r.enabled = true;
                    Vector2 mid = (previous + next) * 0.5f;
                    r.transform.localPosition = new Vector3(mid.x, mid.y, 0f);
                    r.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    r.transform.localScale = new Vector3(len + thickness * 0.5f, thickness, 1f);
                    r.color = color;
                }

                previous = next;
            }

            Vector2 tip = PathCurve.Evaluate(from, to, 1f, curvature);
            Vector2 dir = PathCurve.Tangent(from, to, 1f, curvature);
            Vector2 headCenter = tip - dir * (headSize * 0.5f);

            head.transform.localPosition = new Vector3(headCenter.x, headCenter.y, 0f);
            head.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            head.transform.localScale = new Vector3(headSize, headSize, 1f);
            head.color = color;
        }

        public void Hide()
        {
            if (root != null)
            {
                root.SetActive(false);
            }
        }

        public void Dispose()
        {
            MapSpriteSet.SafeDestroy(root);
            MapSpriteSet.SafeDestroy(lineSprite);
            MapSpriteSet.SafeDestroy(headSprite);
            MapSpriteSet.SafeDestroy(lineTexture);
            MapSpriteSet.SafeDestroy(headTexture);
        }

        // ------------------------------------------------------------ helpers

        private static Texture2D CreateLineTexture()
        {
            const int size = 4;
            Color32[] px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = new Color32(255, 255, 255, 255);
            }

            return MakeTexture(px, size, size, "StrelkaChiziqTex");
        }

        /// <summary>O'ngga qaragan uchburchak: uchi o'ng chetda.</summary>
        private static Texture2D CreateHeadTexture()
        {
            const int size = 32;
            Color32[] px = new Color32[size * size];
            float center = size * 0.5f;

            for (int x = 0; x < size; x++)
            {
                float half = (1f - (x + 0.5f) / size) * center;
                for (int y = 0; y < size; y++)
                {
                    float dist = Mathf.Abs(y + 0.5f - center);
                    float a = Mathf.Clamp01(half - dist + 0.5f);
                    if (a > 0f)
                    {
                        px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
            }

            return MakeTexture(px, size, size, "StrelkaUchTex");
        }

        private static Texture2D MakeTexture(Color32[] px, int w, int h, string textureName)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = textureName;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}