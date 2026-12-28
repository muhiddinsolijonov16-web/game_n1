using System.Collections.Generic;
using UnityEngine;

// Uchib/yurib ketayotgan tank va raketalar (rasm kod bilan yasaladi)
public sealed class WeaponLayer : System.IDisposable
{
    private sealed class Shot
    {
        public Transform Body;
        public Vector2 From, To;
        public float Time, Duration;
        public System.Action OnHit;
        public SpriteRenderer Tank; // faqat tank uchun
        public float Angle, Goal;
    }

    private sealed class Blast
    {
        public SpriteRenderer View;
        public float Time;
    }

    private readonly List<Blast> blasts = new List<Blast>();
    private readonly Dictionary<string, Sprite> cells = new Dictionary<string, Sprite>();
    private readonly List<Shot> shots = new List<Shot>();
    private readonly Sprite square;
    private readonly Sprite[] frames = new Sprite[32];

    public WeaponLayer()
    {
        Texture2D t = Texture2D.whiteTexture;
        square = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
    }

    public void Launch(bool rocket, Vector2 from, Vector2 to, Color tankColor, System.Action onHit, float flightSeconds = 0f)
    {
        var body = new GameObject(rocket ? "Raketa" : "Tank").transform;
        Vector2 d = to - from;
        Texture2D art = rocket ? null : Resources.Load<Texture2D>("Units/tank_sheet");
        if (art == null)
            body.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);

        SpriteRenderer tank = null;
        if (art != null)
        {
            var r = body.gameObject.AddComponent<SpriteRenderer>();
            r.sortingOrder = 500;
            r.color = tankColor;
            tank = r;
        }
        else if (rocket && Resources.Load<Texture2D>("Units/rocket_sheet") != null)
        {
            // 8 yo'nalishdan eng yaqini olinadi, qolgan kichik burchakka buriladi
            float angle = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 360f);
            int dir = Mathf.RoundToInt(angle / 45f) % 8;
            body.rotation = Quaternion.Euler(0f, 0f, Mathf.DeltaAngle(dir * 45f, angle));

            var r = body.gameObject.AddComponent<SpriteRenderer>();
            r.sprite = Cell("Units/rocket_sheet", dir, 1.3f);
            r.sortingOrder = 550;
        }
        else if (rocket)
        {
            Part(body, Vector2.zero, new Vector2(0.8f, 0.22f), Color.white);
            Part(body, new Vector2(0.45f, 0f), new Vector2(0.18f, 0.18f), Color.red);
            Part(body, new Vector2(-0.5f, 0f), new Vector2(0.25f, 0.14f), new Color(1f, 0.6f, 0f));
        }
        else
        {
            Part(body, Vector2.zero, new Vector2(0.8f, 0.5f), new Color(0.25f, 0.35f, 0.15f));
            Part(body, Vector2.zero, new Vector2(0.35f, 0.3f), new Color(0.45f, 0.55f, 0.25f));
            Part(body, new Vector2(0.4f, 0f), new Vector2(0.45f, 0.1f), Color.black);
        }

        body.position = from;
        var shot = new Shot { Body = body, From = from, To = to, OnHit = onHit, Tank = tank,
            Angle = 270f, Goal = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg,
            Duration = Mathf.Max(0.5f, d.magnitude / (rocket ? 5f : 1.5f)) };
        // online: uchish vaqti serverdagidek, tank darrov nishonga qaraydi
        if (flightSeconds > 0f)
        {
            shot.Duration = flightSeconds;
            shot.Angle = shot.Goal;
        }
        if (tank != null) Draw(shot, false);
        shots.Add(shot);
    }

    public void Tick(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot s = shots[i];
            // tank avval joyida nishon tomonga buriladi, keyin yuradi
            if (s.Tank != null && Mathf.Abs(Mathf.DeltaAngle(s.Angle, s.Goal)) > 0.5f)
            {
                s.Angle = Mathf.MoveTowardsAngle(s.Angle, s.Goal, 240f * dt);
                Draw(s, true);
                continue;
            }

            s.Time += dt;
            if (s.Tank != null) Draw(s, true);
            s.Body.position = Vector2.Lerp(s.From, s.To, s.Time / s.Duration);
            if (s.Time < s.Duration) continue;

            shots.RemoveAt(i);
            if (s.Body != null) Object.Destroy(s.Body.gameObject);
            Explode(s.To, s.Tank == null ? 2.2f : 1.3f); // raketa portlashi kattaroq
            s.OnHit();
        }

        // portlash animatsiyasi: 8 kadr, 0.7 soniya
        for (int i = blasts.Count - 1; i >= 0; i--)
        {
            Blast b = blasts[i];
            if (b.View == null) // sahna yopilganda obyekt allaqachon o'chgan bo'lishi mumkin
            {
                blasts.RemoveAt(i);
                continue;
            }
            b.Time += dt;
            int frame = (int)(b.Time / 0.7f * 8f);
            if (frame >= 8)
            {
                Object.Destroy(b.View.gameObject);
                blasts.RemoveAt(i);
                continue;
            }
            b.View.sprite = Cell("Units/explosion_sheet", frame, 1f);
        }
    }

    private void Explode(Vector2 at, float size)
    {
        if (Resources.Load<Texture2D>("Units/explosion_sheet") == null) return;

        var view = new GameObject("Portlash").AddComponent<SpriteRenderer>();
        view.transform.position = at;
        view.transform.localScale = Vector3.one * size;
        view.sprite = Cell("Units/explosion_sheet", 0, 1f);
        view.sortingOrder = 600;
        blasts.Add(new Blast { View = view });
    }

    // 4x2 katakli rasmdan bitta kadr (width = o'yindagi kengligi)
    private Sprite Cell(string path, int index, float width)
    {
        string key = path + index;
        Sprite sprite;
        if (!cells.TryGetValue(key, out sprite))
        {
            Texture2D art = Resources.Load<Texture2D>(path);
            float w = art.width / 4f, h = art.height / 2f;
            sprite = Sprite.Create(art, new Rect(index % 4 * w, (1 - index / 4) * h, w, h), new Vector2(0.5f, 0.5f), w / width);
            cells[key] = sprite;
        }
        return sprite;
    }

    // Rasmlar to'plamidan kerakli yo'nalish (16 ta) va g'ildirak kadri (2 ta) tanlanadi
    private void Draw(Shot s, bool moving)
    {
        Texture2D art = Resources.Load<Texture2D>("Units/tank_sheet");
        int dir = Mathf.RoundToInt(Mathf.Repeat(s.Angle, 360f) / 22.5f) % 16;
        int frame = moving ? (int)(Time.time * 10f) % 2 : 0;
        int key = frame * 16 + dir;

        if (frames[key] == null)
        {
            float w = art.width / 16f, h = art.height / 2f;
            frames[key] = Sprite.Create(art, new Rect(dir * w, (1 - frame) * h, w, h), new Vector2(0.5f, 0.38f), w / 1.3f);
        }
        s.Tank.sprite = frames[key];
    }

    private void Part(Transform parent, Vector2 pos, Vector2 size, Color color)
    {
        var r = new GameObject("Qism").AddComponent<SpriteRenderer>();
        r.transform.SetParent(parent, false);
        r.transform.localPosition = pos;
        r.transform.localScale = size;
        r.sprite = square;
        r.color = color;
        r.sortingOrder = 500 + parent.childCount;
    }

    public void Dispose()
    {
        // Play to'xtaganda Unity obyektlarni bizdan oldin o'chirishi mumkin
        foreach (Shot s in shots) if (s.Body != null) Object.Destroy(s.Body.gameObject);
        shots.Clear();
        foreach (Blast b in blasts) if (b.View != null) Object.Destroy(b.View.gameObject);
        blasts.Clear();
        foreach (Sprite c in cells.Values) Object.Destroy(c);
        Object.Destroy(square);
        foreach (Sprite f in frames) if (f != null) Object.Destroy(f);
    }
}