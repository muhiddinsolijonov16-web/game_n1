using Game.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Sozlamalar oynasi: musiqa va effekt balandligi, titrash. Hammasi kod bilan yasaladi.</summary>
public static class SettingsPanel
{
    private static readonly Color Dim = new Color(0.02f, 0.05f, 0.12f, 0.85f);
    private static readonly Color Window = new Color(0.06f, 0.13f, 0.28f, 1f);
    private static readonly Color Blue = new Color(0.20f, 0.55f, 0.95f, 1f);
    private static readonly Color Gray = new Color(0.30f, 0.36f, 0.50f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.28f, 1f);

    public static GameObject Build(RectTransform parent, Font font)
    {
        // butun ekranni qoraytiradi va orqadagi tugmalar bosilmaydi
        Image dim = MakeImage(parent, "Sozlamalar", Dim);
        dim.raycastTarget = true;
        Fill(dim.rectTransform, Vector2.zero, Vector2.one);
        // xavfsiz maydondan tashqaridagi chetlar ham qoraysin
        dim.rectTransform.offsetMin = new Vector2(-200f, -200f);
        dim.rectTransform.offsetMax = new Vector2(200f, 200f);
        GameObject root = dim.gameObject;

        Image window = MakeImage(dim.rectTransform, "Oyna", Window);
        window.raycastTarget = true;
        RectTransform box = window.rectTransform;
        Put(box, Vector2.zero, new Vector2(900f, 1660f));

        MakeText(box, font, "SOZLAMALAR", 70, TextAnchor.MiddleCenter, new Vector2(0f, 740f), 800f).color = Gold;

        VolumeRow(box, font, "Musiqa", 570f, GameAudio.MusicVolume, v => GameAudio.MusicVolume = v);
        Slider sfx = VolumeRow(box, font, "Ovoz effektlari", 330f, GameAudio.SfxVolume, v => GameAudio.SfxVolume = v);
        // surgich qo'yib yuborilganda namuna ovozi
        var release = sfx.gameObject.AddComponent<EventTrigger>();
        var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ => GameAudio.Play("click"));
        release.triggers.Add(up);

        Text vibrationLabel = null;
        Button vibration = MakeButton(box, font, "Titrash", Blue, new Vector2(0f, 130f), () =>
        {
            GameAudio.Vibration = !GameAudio.Vibration;
            vibrationLabel.text = VibrationText();
            PaintVibration(vibrationLabel);
            GameAudio.Click();
            GameAudio.Vibrate(60);
        });
        vibrationLabel = vibration.GetComponentInChildren<Text>();
        vibrationLabel.text = VibrationText();
        PaintVibration(vibrationLabel);

        Text status = MakeText(box, font, "", 34, TextAnchor.MiddleCenter, new Vector2(0f, -610f), 800f);
        status.color = Gold;

        Button copy = MakeButton(box, font, "Kodni nusxalash", Blue, new Vector2(-185f, -190f), () =>
        {
            GameAudio.Click();
            GUIUtility.systemCopyBuffer = PlayerProfile.RecoveryCode;
            status.text = "Nusxalandi. Kodni hech kimga bermang!";
        });

        // hisob almashadi, shuning uchun ikki marta bosish kerak
        float confirmUntil = 0f;
        Button restore = MakeButton(box, font, "Koddan tiklash", Gray, new Vector2(185f, -190f), async () =>
        {
            GameAudio.Click();
            if (Time.unscaledTime > confirmUntil)
            {
                confirmUntil = Time.unscaledTime + 5f;
                status.text = "Kodni nusxalab, yana bir marta bosing";
                return;
            }
            confirmUntil = 0f;
            status.text = "Tekshirilmoqda...";
            string error = await PlayerProfile.Restore(GUIUtility.systemCopyBuffer);
            if (status != null) status.text = error ?? "Tiklandi. O'yinni qayta oching";
        });

        Narrow(copy);
        Narrow(restore);

        float switchUntil = 0f;
        bool busy = false;
        MakeButton(box, font, "Google bilan kirish", Blue, new Vector2(0f, -340f), async () =>
        {
            GameAudio.Click();
            if (busy) return;
            busy = true;
            bool switching = Time.unscaledTime < switchUntil;
            switchUntil = 0f;
            status.text = "Kutilmoqda...";
            string error = switching
                ? await PlayerProfile.SwitchToGoogle()
                : await PlayerProfile.SignInWithGoogle();
            busy = false;
            if (status == null) return;
            if (error == PlayerProfile.GoogleHasOtherAccount)
            {
                switchUntil = Time.unscaledTime + 30f;
                status.text = "Google'da boshqa hisob bor. O'tish uchun yana bosing";
                return;
            }
            status.text = error ?? "Google ulandi. O'yinni qayta oching";
        });

        float deleteUntil = 0f;
        MakeButton(box, font, "Hisobni o'chirish", Gray, new Vector2(0f, -490f), async () =>
        {
            GameAudio.Click();
            if (busy) return;
            if (Time.unscaledTime > deleteUntil)
            {
                deleteUntil = Time.unscaledTime + 5f;
                status.text = "Hammasi o'chadi! Tasdiqlash uchun yana bosing";
                return;
            }
            deleteUntil = 0f;
            busy = true;
            status.text = "O'chirilmoqda...";
            string error = await PlayerProfile.DeleteAccount();
            busy = false;
            if (status != null) status.text = error ?? "Hisob o'chirildi. O'yinni qayta oching";
        });

        MakeButton(box, font, "Yopish", Gray, new Vector2(0f, -730f), () =>
        {
            GameAudio.Click();
            PlayerPrefs.Save();
            root.SetActive(false);
        });

        root.SetActive(false);
        return root;
    }

    // yonma-yon turadigan yarim enli tugma
    private static void Narrow(Button button)
    {
        ((RectTransform)button.transform).sizeDelta = new Vector2(350f, 130f);
        Text label = button.GetComponentInChildren<Text>();
        label.fontSize = 36;
        label.rectTransform.sizeDelta = new Vector2(340f, 80f);
    }

    private static string VibrationText()
    {
        return GameAudio.Vibration ? "Titrash: yoqilgan" : "Titrash: o'chirilgan";
    }

    private static void PaintVibration(Text label)
    {
        label.transform.parent.GetComponent<Image>().color = GameAudio.Vibration ? Blue : Gray;
    }

    // Nomi, foizi va surgich
    private static Slider VolumeRow(
        RectTransform box, Font font, string title, float y, float value, UnityEngine.Events.UnityAction<float> changed)
    {
        MakeText(box, font, title, 46, TextAnchor.MiddleLeft, new Vector2(0f, y + 60f), 720f);
        Text percent = MakeText(box, font, "", 46, TextAnchor.MiddleRight, new Vector2(0f, y + 60f), 720f);
        percent.color = Gold;

        // ko'rinmas keng maydon: barmoq bilan ushlash oson bo'lsin
        Image area = MakeImage(box, title + " surgichi", Color.clear);
        area.raycastTarget = true;
        Put(area.rectTransform, new Vector2(0f, y - 30f), new Vector2(720f, 100f));

        Image back = MakeImage(area.rectTransform, "Fon", new Color(0f, 0f, 0f, 0.55f));
        Fill(back.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));

        Image fill = MakeImage(area.rectTransform, "To'lgan", Blue);
        Fill(fill.rectTransform, new Vector2(0f, 0.38f), new Vector2(1f, 0.62f));

        var track = new GameObject("Yo'lak", typeof(RectTransform)).GetComponent<RectTransform>();
        track.SetParent(area.rectTransform, false);
        Fill(track, Vector2.zero, Vector2.one);

        Image handle = MakeImage(track, "Dastak", Color.white);
        handle.sprite = Circle();
        handle.raycastTarget = true;

        Slider slider = area.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        // Slider balandlikni yo'lakka cho'zadi, shuning uchun faqat eni beriladi
        handle.rectTransform.sizeDelta = new Vector2(100f, 0f);
        handle.preserveAspect = true;
        slider.SetValueWithoutNotify(value);
        percent.text = Mathf.RoundToInt(value * 100f) + "%";
        slider.onValueChanged.AddListener(v =>
        {
            percent.text = Mathf.RoundToInt(v * 100f) + "%";
            changed(v);
        });
        return slider;
    }

    private static Sprite circle;

    private static Sprite Circle()
    {
        if (circle != null) return circle;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - d)));
            }
        }

        texture.Apply();
        circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return circle;
    }

    private static Image MakeImage(RectTransform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text MakeText(
        RectTransform parent, Font font, string value, int size, TextAnchor anchor, Vector2 position, float width)
    {
        var go = new GameObject("Yozuv", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = anchor;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        Put(text.rectTransform, position, new Vector2(width, 80f));
        return text;
    }

    private static Button MakeButton(
        RectTransform parent, Font font, string label, Color color, Vector2 position,
        UnityEngine.Events.UnityAction onClick)
    {
        Image image = MakeImage(parent, label + " tugmasi", color);
        image.raycastTarget = true;
        Put(image.rectTransform, position, new Vector2(720f, 130f));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        MakeText(image.rectTransform, font, label, 48, TextAnchor.MiddleCenter, Vector2.zero, 700f);
        return button;
    }

    private static void Put(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Fill(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}