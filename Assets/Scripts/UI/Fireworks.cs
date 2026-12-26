using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// G'alaba salyuti: raketa pastdan uchib chiqib, rangli uchqunlarga portlaydi
public class Fireworks : MonoBehaviour
{
    private const float Duration = 6f;      // necha soniya otiladi
    private const float Interval = 0.45f;   // raketalar orasidagi vaqt
    private const int Sparks = 36;          // bitta portlashdagi uchqunlar
    private const float Gravity = 420f;

    private class Spark
    {
        public Image Image;
        public Vector2 Velocity;
        public float Age, Life, Size;
        public Color Color;
        public bool Rocket;
    }

    private static readonly Color[] Palette =
    {
        new Color(1f, 0.82f, 0.2f), new Color(1f, 0.3f, 0.3f), new Color(0.35f, 0.75f, 1f),
        new Color(0.4f, 1f, 0.4f), new Color(1f, 0.45f, 0.9f), Color.white
    };

    private static Sprite dot;
    private readonly List<Spark> active = new List<Spark>();
    private readonly Stack<Image> pool = new Stack<Image>();
    private float time;
    private float nextLaunch;

    private void OnEnable()
    {
        time = 0f;
        nextLaunch = 0f;
    }

    private void OnDisable()
    {
        for (int i = active.Count - 1; i >= 0; i--) Remove(i);
    }

    private void Update()
    {
        // o'yin to'xtatilgan bo'lsa ham salyut harakatlanadi
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        time += dt;
        if (time < Duration && time >= nextLaunch)
        {
            nextLaunch = time + Interval;
            Launch();
        }

        for (int i = active.Count - 1; i >= 0; i--)
        {
            Spark s = active[i];
            s.Age += dt;
            RectTransform rect = s.Image.rectTransform;
            s.Velocity.y -= Gravity * dt;
            if (!s.Rocket) s.Velocity *= 1f - 1.6f * dt;
            rect.anchoredPosition += s.Velocity * dt;

            float left = 1f - s.Age / s.Life;
            Color color = s.Color;
            color.a = s.Rocket ? 1f : Mathf.Clamp01(left * 1.8f);
            s.Image.color = color;
            rect.sizeDelta = Vector2.one * (s.Rocket ? s.Size : s.Size * (0.4f + 0.6f * Mathf.Clamp01(left)));

            if (s.Age < s.Life) continue;

            Vector2 position = rect.anchoredPosition;
            bool explode = s.Rocket;
            Color burst = s.Color;
            Remove(i);
            if (explode) Explode(position, burst);
        }
    }

    // Pastdan bitta raketa uchiradi
    private void Launch()
    {
        Rect area = ((RectTransform)transform).rect;
        float x = Random.Range(-0.4f, 0.4f) * area.width;
        float height = Random.Range(0.55f, 0.85f) * area.height;
        float life = Random.Range(0.7f, 0.95f);
        // tanlangan balandlikka yetadigan boshlang'ich tezlik
        float speed = height / life + 0.5f * Gravity * life;
        Add(new Vector2(x, -area.height * 0.5f), new Vector2(Random.Range(-40f, 40f), speed),
            life, 18f, Palette[Random.Range(0, Palette.Length)], true);
    }

    private void Explode(Vector2 position, Color color)
    {
        for (int i = 0; i < Sparks; i++)
        {
            float angle = (i + Random.value * 0.5f) / Sparks * Mathf.PI * 2f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Add(position, direction * Random.Range(250f, 620f), Random.Range(0.9f, 1.5f),
                Random.Range(16f, 28f), color, false);
        }
    }

    private void Add(Vector2 position, Vector2 velocity, float life, float size, Color color, bool rocket)
    {
        Image image;
        if (pool.Count > 0)
        {
            image = pool.Pop();
        }
        else
        {
            var go = new GameObject("Uchqun", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            image = go.GetComponent<Image>();
            image.sprite = Dot();
            image.raycastTarget = false;   // tugmalar bosilaveradi
        }

        image.gameObject.SetActive(true);
        image.color = color;
        image.rectTransform.anchoredPosition = position;
        image.rectTransform.sizeDelta = Vector2.one * size;
        active.Add(new Spark { Image = image, Velocity = velocity, Life = life, Size = size, Color = color, Rocket = rocket });
    }

    private void Remove(int index)
    {
        Image image = active[index].Image;
        active.RemoveAt(index);
        if (image == null) return;

        image.gameObject.SetActive(false);
        pool.Push(image);
    }

    // Yumshoq chetli doira
    private static Sprite Dot()
    {
        if (dot != null) return dot;

        const int size = 32;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        var center = new Vector2(size, size) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / (size * 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - distance) * 2.5f)));
            }
        }

        texture.Apply();
        dot = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return dot;
    }
}