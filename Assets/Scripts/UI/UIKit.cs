using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Interfeys qurish uchun yordamchilar. Rasmlar: Resources/UI2 (yangi) va Resources/UI (eski).
/// </summary>
public static class UIKit
{
    public static readonly Color Gold = new Color(1f, 0.80f, 0.20f, 1f);
    public static readonly Color Soft = new Color(0.72f, 0.77f, 0.88f, 1f);
    public static readonly Color Green = new Color(0.55f, 0.95f, 0.35f, 1f);
    public static readonly Color Ink = new Color(0.10f, 0.08f, 0.05f, 1f);
    public static readonly Color Dim = new Color(0.02f, 0.04f, 0.10f, 0.55f);

    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    private static Font font;

    public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    // cho'ziladigan rasmlarning chetlari: chap, past, o'ng, tepa (piksel)
    private static Vector4 BorderOf(string name)
    {
        if (name == "panel") return new Vector4(40f, 40f, 40f, 40f);
        if (name == "row") return new Vector4(24f, 24f, 24f, 24f);
        if (name == "slot") return new Vector4(18f, 18f, 18f, 18f);
        if (name == "title") return new Vector4(56f, 50f, 56f, 50f);
        if (name.StartsWith("btn_")) return new Vector4(34f, 34f, 34f, 34f);
        return Vector4.zero;
    }

    public static Sprite Art(string name)
    {
        if (sprites.TryGetValue(name, out Sprite cached) && cached != null) return cached;

        Texture2D texture = Resources.Load<Texture2D>("UI2/" + name);
        if (texture == null) texture = Resources.Load<Texture2D>("UI/" + name);
        if (texture == null)
        {
            Debug.LogWarning("[UIKit] Rasm topilmadi: " + name);
            return null;
        }

        texture.wrapMode = TextureWrapMode.Clamp;
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, BorderOf(name));
        sprites[name] = sprite;
        return sprite;
    }

    // ------------------------------------------------------------ joylashtirish

    public static RectTransform Node(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rect, Vector2 anchor, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    /// <summary>Ota-element markazidan x, tepa chetidan pastga y.</summary>
    public static void Top(RectTransform rect, float x, float y, float width, float height) =>
        Place(rect, new Vector2(0.5f, 1f), x, -y, width, height);

    // ------------------------------------------------------------ elementlar

    public static Image Box(Transform parent, string name, Color color)
    {
        Image image = Node(parent, name).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static Image Panel(Transform parent, string art)
    {
        Image image = Box(parent, art, Color.white);
        image.sprite = Art(art);
        image.type = Image.Type.Sliced;
        return image;
    }

    public static Image Icon(Transform parent, string art, float x, float y, float size)
    {
        Image image = Box(parent, art, Color.white);
        image.sprite = Art(art);
        image.preserveAspect = true;
        Top(image.rectTransform, x, y, size, size);
        return image;
    }

    public static Text Label(Transform parent, string value, int size, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        Text text = Node(parent, "Yozuv").gameObject.AddComponent<Text>();
        text.font = Font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = anchor;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        var shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(2f, -3f);
        return text;
    }

    /// <summary>Uzun tarjima sig'masa, yozuv o'zi kichrayadi.</summary>
    public static Text Fit(Text text)
    {
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 18;
        text.resizeTextMaxSize = text.fontSize;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    public static Button Clickable(Image image, UnityAction onClick)
    {
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (onClick != null) button.onClick.AddListener(onClick);
        button.onClick.AddListener(Game.View.GameAudio.Click);
        return button;
    }

    /// <summary>Matnli tugma. art: btn_gold, btn_blue, btn_dark, btn_green, btn_red.</summary>
    public static Button TextButton(Transform parent, string art, string label, int size, UnityAction onClick)
    {
        Image image = Panel(parent, art);
        image.name = label + " tugmasi";
        Button button = Clickable(image, onClick);
        Text text = Fit(Label(image.transform, label, size));
        Stretch(text.rectTransform, 24f, 8f, 24f, 8f);
        if (art == "btn_gold")
        {
            text.color = Ink;
            text.GetComponent<Shadow>().effectColor = new Color(1f, 1f, 1f, 0.35f);
        }
        return button;
    }

    public static Text TextOf(Button button) => button.GetComponentInChildren<Text>(true);

    public static void Skin(Button button, string art)
    {
        var image = (Image)button.targetGraphic;
        image.sprite = Art(art);
        Text text = TextOf(button);
        if (text != null) text.color = art == "btn_gold" ? Ink : Color.white;
    }

    /// <summary>Chapdan to'ladigan chiziq. Qaytgan rasmni SetBar bilan boshqaring.</summary>
    public static Image Bar(RectTransform holder, Color color)
    {
        Image back = Panel(holder, "slot");
        Stretch(back.rectTransform);
        Image fill = Box(back.transform, "To'lgan", color);
        Stretch(fill.rectTransform, 6f, 6f, 6f, 6f);
        return fill;
    }

    public static void SetBar(Image fill, float value)
    {
        value = Mathf.Clamp01(value);
        fill.enabled = value > 0f;
        RectTransform rect = fill.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(value, 1f);
        rect.offsetMin = new Vector2(6f, 6f);
        rect.offsetMax = new Vector2(value >= 1f ? -6f : 0f, -6f);
    }

    /// <summary>Sarlavha lentasi: ikki yonida oltin qanot.</summary>
    public static Text Title(Transform parent, string value, float y, float width)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            Image wing = Box(parent, "Qanot", Color.white);
            wing.sprite = Art("wing");
            Top(wing.rectTransform, side * (width / 2f + 34f), y, 120f, 76f);
            wing.rectTransform.localScale = new Vector3(-side, 1f, 1f);
        }

        Image plate = Panel(parent, "title");
        Top(plate.rectTransform, 0f, y, width, 130f);
        Text text = Fit(Label(plate.transform, value, 62));
        Stretch(text.rectTransform, 40f, 14f, 40f, 14f);
        return text;
    }
}
