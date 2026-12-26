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
    }

    private readonly List<Shot> shots = new List<Shot>();
    private readonly Sprite square;

    public WeaponLayer()
    {
        Texture2D t = Texture2D.whiteTexture;
        square = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width);
    }

    public void Launch(bool rocket, Vector2 from, Vector2 to, System.Action onHit)
    {
        var body = new GameObject(rocket ? "Raketa" : "Tank").transform;
        Vector2 d = to - from;
        body.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);

        if (rocket)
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
        shots.Add(new Shot { Body = body, From = from, To = to, OnHit = onHit,
            Duration = Mathf.Max(0.5f, d.magnitude / (rocket ? 5f : 1.5f)) });
    }

    public void Tick(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot s = shots[i];
            s.Time += dt;
            s.Body.position = Vector2.Lerp(s.From, s.To, s.Time / s.Duration);
            if (s.Time < s.Duration) continue;

            shots.RemoveAt(i);
            Object.Destroy(s.Body.gameObject);
            s.OnHit();
        }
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
        foreach (Shot s in shots) Object.Destroy(s.Body.gameObject);
        shots.Clear();
        Object.Destroy(square);
    }
}