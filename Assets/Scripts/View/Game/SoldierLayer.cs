using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Yo'ldagi askarlarni (GameState.Soldiers) chizadi: har bir askar uchun sprite, qal'alar orasidagi egri chiziq
    /// bo'ylab silliq harakat. Hamma askar bitta yo'ldan (bir qatorda) yuradi. Hali chiqmagan askar
    /// (ElapsedTicks manfiy) ko'rinmaydi va qal'adan birin-ketin chiqadi. Sprite'lar qayta ishlatiladi (pool).
    /// Qoidalarga ta'sir qilmaydi, faqat ko'rinish.
    /// </summary>
    public sealed class SoldierLayer : System.IDisposable
    {
        private sealed class SoldierSprite
        {
            public SpriteRenderer Renderer;
            public bool Seen;
            public int Phase;   // har askar qadamni har xil kadrdan boshlaydi
        }

        private const float ArtHeight = 0.58f;
        private const float StepFramesPerSecond = 6f;
        private const float StepLift = 0.04f;
        private const float HideRadius = 0.65f;

        private readonly GameObject root;
        private readonly Texture2D texture;
        private readonly Sprite sprite;
        private readonly float size;
        private readonly float curvature;
        private readonly int sortingOrder;
        private readonly float bobAmplitude;
        private readonly float bobFrequency;
        private readonly Dictionary<SoldierInTransit, SoldierSprite> active = new Dictionary<SoldierInTransit, SoldierSprite>();
        private readonly Stack<SoldierSprite> pool = new Stack<SoldierSprite>();
        private readonly List<SoldierInTransit> removeBuffer = new List<SoldierInTransit>();

        public SoldierLayer(
            Transform parent, float soldierSize, float pathCurvature, int order,
            float bobHeight, float bobSpeed)
        {
            size = Mathf.Max(0.05f, soldierSize);
            curvature = pathCurvature;
            sortingOrder = order;
            bobAmplitude = Mathf.Max(0f, bobHeight);
            bobFrequency = bobSpeed;

            root = new GameObject("Askarlar");
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
            }

            texture = CreateTexture();
            sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.3f),
                texture.height);
            sprite.name = "AskarSprite";
        }

        /// <summary>Har kadrda chaqiriladi: yo'ldagi askarlar bilan sprite'larni moslashtiradi.</summary>
        public void Sync(
            IList<SoldierInTransit> soldiers,
            IReadOnlyList<Vector2> anchors,
            float tickFraction,
            System.Func<int, Color> colorOf)
        {
            if (soldiers == null || anchors == null)
            {
                return;
            }

            foreach (SoldierSprite item in active.Values)
            {
                item.Seen = false;
            }

            for (int i = 0; i < soldiers.Count; i++)
            {
                SoldierInTransit soldier = soldiers[i];
                if (soldier == null) continue;
                if (soldier.FromId < 0 || soldier.FromId >= anchors.Count) continue;
                if (soldier.ToId < 0 || soldier.ToId >= anchors.Count) continue;

                SoldierSprite view;
                if (!active.TryGetValue(soldier, out view))
                {
                    view = Acquire();
                    active[soldier] = view;
                }

                view.Seen = true;

                // ElapsedTicks manfiy bo'lsa, askar hali chiqmagan: qal'ada kutmoqda va ko'rinmaydi
                float elapsed = soldier.ElapsedTicks + tickFraction;
                if (elapsed < 0f)
                {
                    view.Renderer.enabled = false;
                    continue;
                }

                view.Renderer.enabled = true;

                Vector2 from = anchors[soldier.FromId];
                Vector2 to = anchors[soldier.ToId];
                float total = Mathf.Max(1, soldier.TotalTicks);
                float progress = Mathf.Clamp01(elapsed / total);

                Vector2 position = PathCurve.Evaluate(from, to, progress, curvature);
                // kadrli yurishda sakrash kerak emas
                if (UnitArt.Walk(soldier.OwnerId, false) == null)
                {
                    position.y += Mathf.Abs(Mathf.Sin(progress * bobFrequency * Mathf.PI)) * bobAmplitude;
                }

                view.Renderer.transform.localPosition = new Vector3(position.x, position.y, 0f);

                Color color = colorOf != null ? colorOf(soldier.OwnerId) : Color.white;
                view.Renderer.color = Color.Lerp(color, Color.white, 0.35f);

                // askar rasmi bo'lsa, egasining rangidagisi qo'yiladi
                Sprite art = UnitArt.Soldier(soldier.OwnerId);

                // yurish kadrlari: sekundiga StepFramesPerSecond marta almashadi
                Vector2 direction = to - from;
                Sprite[] frames = UnitArt.Walk(soldier.OwnerId, direction.y > 0f);
                if (frames != null)
                {
                    float walkTime = Time.time * StepFramesPerSecond + view.Phase;
                    art = frames[Mathf.FloorToInt(walkTime) % frames.Length];

                    // har qadamda biroz ko'tarilib tushadi
                    position.y += Mathf.Abs(Mathf.Sin(walkTime * Mathf.PI * 0.5f)) * StepLift;
                    view.Renderer.transform.localPosition = new Vector3(position.x, position.y, 0f);
                }

                // bino ichidan chiqib, ichiga kirgandek: baza yaqinida askar ko'rinmaydi
                if ((position - from).sqrMagnitude < HideRadius * HideRadius
                    || (position - to).sqrMagnitude < HideRadius * HideRadius)
                {
                    view.Renderer.enabled = false;
                }

                // rasm o'ngga qaragan: chapga yurganda aks ettiriladi
                view.Renderer.flipX = direction.x < 0f;
                if (art != null)
                {
                    view.Renderer.sprite = art;
                    view.Renderer.color = Color.white;
                    view.Renderer.transform.localScale = new Vector3(ArtHeight, ArtHeight, 1f);
                }
            }

            removeBuffer.Clear();
            foreach (KeyValuePair<SoldierInTransit, SoldierSprite> pair in active)
            {
                if (!pair.Value.Seen)
                {
                    removeBuffer.Add(pair.Key);
                }
            }

            for (int i = 0; i < removeBuffer.Count; i++)
            {
                Release(active[removeBuffer[i]]);
                active.Remove(removeBuffer[i]);
            }
        }

        /// <summary>Hamma askar sprite'ini yashiradi.</summary>
        public void Clear()
        {
            foreach (SoldierSprite item in active.Values)
            {
                Release(item);
            }

            active.Clear();
        }

        public void Dispose()
        {
            active.Clear();
            pool.Clear();
            removeBuffer.Clear();
            MapSpriteSet.SafeDestroy(root);
            MapSpriteSet.SafeDestroy(sprite);
            MapSpriteSet.SafeDestroy(texture);
        }

        // ------------------------------------------------------------ helpers

        private SoldierSprite Acquire()
        {
            if (pool.Count > 0)
            {
                SoldierSprite reused = pool.Pop();
                reused.Renderer.gameObject.SetActive(true);
                return reused;
            }

            GameObject go = new GameObject("Askar");
            go.transform.SetParent(root.transform, false);
            go.transform.localScale = new Vector3(size, size, 1f);
            go.transform.rotation = MapCameraFitter.Billboard;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;

            SoldierSprite created = new SoldierSprite();
            created.Phase = active.Count % UnitArt.WalkFrames;
            created.Renderer = renderer;
            return created;
        }

        private void Release(SoldierSprite item)
        {
            if (item == null || item.Renderer == null)
            {
                return;
            }

            item.Renderer.gameObject.SetActive(false);
            pool.Push(item);
        }

        /// <summary>Kichik odamcha: bosh (doira) va tana (ellips). Oq rangda, rang tashqaridan beriladi.</summary>
        private static Texture2D CreateTexture()
        {
            const int w = 16;
            const int h = 24;
            Color32[] px = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    float fy = y + 0.5f;

                    float hx = fx - 8f;
                    float hy = fy - 19f;
                    bool head = hx * hx + hy * hy <= 4.2f * 4.2f;

                    float bx = (fx - 8f) / 4.6f;
                    float by = (fy - 9f) / 7.0f;
                    bool body = bx * bx + by * by <= 1f;

                    if (head || body)
                    {
                        px[y * w + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "AskarTex";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}