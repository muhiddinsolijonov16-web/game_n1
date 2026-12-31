using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Sozlamalar: til, musiqa, effektlar, titrash, Google va hisob.
public sealed partial class GameUI
{
    private GameObject settings;
    private Text settingsNote;
    private float restoreUntil;
    private float switchUntil;
    private float deleteUntil;
    private bool accountBusy;

    private void BuildSettings()
    {
        RectTransform w = Window("Sozlamalar", L.T("SOZLAMALAR"), 1520f, out settings, CloseSettings);

        // til: bosilganda ro'yxat ochiladi
        RectTransform language = SettingRow(w, "ic_lang", "Til / Language", 250f);
        Button pick = UIKit.TextButton(language, "btn_dark", L.Names[L.Language] + "  ▼", 36, ToggleLanguages);
        UIKit.Top((RectTransform)pick.transform, 250f, 70f, 380f, 100f);
        UIKit.Stretch(UIKit.TextOf(pick).rectTransform, 110f, 8f, 16f, 8f);
        Image flag = UIKit.Box(pick.transform, "Bayroq", Color.white);
        flag.sprite = UIKit.Art(L.Flags[L.Language]);
        UIKit.Place(flag.rectTransform, new Vector2(0f, 0.5f), 70f, 0f, 78f, 52f);

        Toggle(SettingRow(w, "ic_music", "Musiqa", 404f),
            () => GameAudio.MusicVolume > 0.01f, on => GameAudio.MusicVolume = on ? 0.7f : 0f);
        Toggle(SettingRow(w, "ic_sound", "Effektlar", 558f),
            () => GameAudio.SfxVolume > 0.01f, on => GameAudio.SfxVolume = on ? 1f : 0f);
        Toggle(SettingRow(w, "ic_vibrate", "Titrash", 712f),
            () => GameAudio.Vibration, on =>
            {
                GameAudio.Vibration = on;
                if (on) GameAudio.Vibrate(60);
            });

        Image line = UIKit.Box(w, "Chiziq", new Color(1f, 0.75f, 0.2f, 0.6f));
        UIKit.Top(line.rectTransform, 0f, 815f, 860f, 3f);
        UIKit.Icon(w, "star_on", 0f, 815f, 54f);

        RectTransform google = SettingRow(w, "ic_google", "Google bilan ulash", 920f);
        Button link = UIKit.TextButton(google, "btn_blue", L.T("Ulash"), 38, OnGoogle);
        UIKit.Top((RectTransform)link.transform, 270f, 70f, 330f, 100f);

        Button copy = UIKit.TextButton(w, "btn_dark", L.T("Kodni nusxalash"), 34, () =>
        {
            GUIUtility.systemCopyBuffer = PlayerProfile.RecoveryCode;
            settingsNote.text = L.T("Nusxalandi. Kodni hech kimga bermang!");
        });
        UIKit.Top((RectTransform)copy.transform, -235f, 1066f, 450f, 100f);
        Button restore = UIKit.TextButton(w, "btn_dark", L.T("Koddan tiklash"), 34, OnRestore);
        UIKit.Top((RectTransform)restore.transform, 235f, 1066f, 450f, 100f);
        Button delete = UIKit.TextButton(w, "btn_red", L.T("Hisobni o'chirish"), 34, OnDeleteAccount);
        UIKit.Top((RectTransform)delete.transform, 235f, 1182f, 450f, 96f);
        Button privacy = UIKit.TextButton(w, "btn_dark", L.T("Maxfiylik siyosati"), 34,
            () => Application.OpenURL(ProfileApi.PageUrl(GameSession.ServerUrl, "/privacy")));
        UIKit.Top((RectTransform)privacy.transform, -235f, 1182f, 450f, 96f);

        settingsNote = UIKit.Fit(UIKit.Label(w, "", 34));
        settingsNote.color = UIKit.Gold;
        UIKit.Top(settingsNote.rectTransform, 0f, 1284f, 920f, 90f);

        Button save = UIKit.TextButton(w, "btn_gold", L.T("Saqlash"), 52, CloseSettings);
        UIKit.Top((RectTransform)save.transform, 0f, 1406f, 560f, 130f);

        BuildLanguageList(w); // oxirida: boshqa elementlar ustida chiqadi
    }

    private RectTransform SettingRow(RectTransform window, string icon, string label, float y)
    {
        Image row = UIKit.Panel(window, "row");
        UIKit.Top(row.rectTransform, 0f, y, 930f, 140f);
        if (icon != null) UIKit.Icon(row.transform, icon, -390f, 70f, 84f);
        Text text = UIKit.Fit(UIKit.Label(row.transform, L.T(label), 40, TextAnchor.MiddleLeft));
        UIKit.Top(text.rectTransform, -110f, 70f, 420f, 80f);
        return row.rectTransform;
    }

    private void Toggle(RectTransform row, System.Func<bool> get, System.Action<bool> set)
    {
        Button button = null;
        Image knob = null;
        System.Action paint = () =>
        {
            bool on = get();
            UIKit.Skin(button, on ? "btn_green" : "btn_dark");
            Text text = UIKit.TextOf(button);
            text.text = on ? "ON" : "OFF";
            UIKit.Stretch(text.rectTransform, on ? 16f : 90f, 8f, on ? 90f : 16f, 8f);
            UIKit.Place(knob.rectTransform, new Vector2(on ? 1f : 0f, 0.5f), on ? -50f : 50f, 0f, 74f, 74f);
        };

        button = UIKit.TextButton(row, "btn_green", "ON", 40, () =>
        {
            set(!get());
            paint();
        });
        UIKit.Top((RectTransform)button.transform, 320f, 70f, 230f, 94f);
        knob = UIKit.Box(button.transform, "Dastak", new Color(0.92f, 0.93f, 0.96f, 1f));
        knob.sprite = Circle();
        paint();
    }

    private static Sprite circle;

    private static Sprite Circle()
    {
        if (circle != null) return circle;

        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(size / 2f - d)));
        }

        texture.Apply();
        circle = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        return circle;
    }

    private void ShowSettings()
    {
        Open(settings);
        settingsNote.text = string.Empty;
        languageList.SetActive(false);
        restoreUntil = switchUntil = deleteUntil = 0f;
    }

    private void CloseSettings()
    {
        PlayerPrefs.Save();
        ShowMenu();
    }

    private GameObject languageList;

    private void BuildLanguageList(RectTransform window)
    {
        Image panel = UIKit.Panel(window, "panel");
        panel.name = "Tillar ro'yxati";
        panel.raycastTarget = true; // orqadagi tugmalar bosilmasin
        UIKit.Top(panel.rectTransform, 0f, 800f, 800f, 1240f);
        languageList = panel.gameObject;

        for (int i = 0; i < L.Names.Length; i++)
        {
            int language = i;
            string art = i == L.Language ? "btn_gold" : "btn_dark";
            Button row = UIKit.TextButton(panel.transform, art, L.Names[i], 44, () => SetLanguage(language));
            UIKit.Top((RectTransform)row.transform, 0f, 88f + i * 118f, 700f, 108f);

            Image flag = UIKit.Box(row.transform, "Bayroq", Color.white);
            flag.sprite = UIKit.Art(L.Flags[i]);
            UIKit.Place(flag.rectTransform, new Vector2(0f, 0.5f), 80f, 0f, 90f, 60f);
        }

        languageList.SetActive(false);
    }

    private void ToggleLanguages()
    {
        languageList.SetActive(!languageList.activeSelf);
    }

    // til o'zgarganda butun interfeys qaytadan quriladi
    private void SetLanguage(int language)
    {
        if (language == L.Language)
        {
            languageList.SetActive(false);
            return;
        }

        L.Language = language;
        GameObject old = canvasObject;
        old.SetActive(false);
        Destroy(old);
        BuildCanvas();
        ShowSettings();
    }

    private async void OnGoogle()
    {
        if (accountBusy) return;
        accountBusy = true;
        bool switching = Time.unscaledTime < switchUntil;
        switchUntil = 0f;
        settingsNote.text = L.T("Kutilmoqda...");
        string error = switching ? await PlayerProfile.SwitchToGoogle() : await PlayerProfile.SignInWithGoogle();
        if (this == null) return;

        accountBusy = false;
        if (error == PlayerProfile.GoogleHasOtherAccount)
        {
            switchUntil = Time.unscaledTime + 30f;
            settingsNote.text = L.T("Google'da boshqa hisob bor. O'tish uchun yana bosing");
            return;
        }
        settingsNote.text = L.T(error ?? "Google ulandi. O'yinni qayta oching");
    }

    // hisob almashadi, shuning uchun ikki marta bosish kerak
    private async void OnRestore()
    {
        if (accountBusy) return;
        if (Time.unscaledTime > restoreUntil)
        {
            restoreUntil = Time.unscaledTime + 5f;
            settingsNote.text = L.T("Kodni nusxalab, yana bir marta bosing");
            return;
        }
        restoreUntil = 0f;
        accountBusy = true;
        settingsNote.text = L.T("Tekshirilmoqda...");
        string error = await PlayerProfile.Restore(GUIUtility.systemCopyBuffer);
        if (this == null) return;

        accountBusy = false;
        settingsNote.text = L.T(error ?? "Tiklandi. O'yinni qayta oching");
    }

    private async void OnDeleteAccount()
    {
        if (accountBusy) return;
        if (Time.unscaledTime > deleteUntil)
        {
            deleteUntil = Time.unscaledTime + 5f;
            settingsNote.text = L.T("Hammasi o'chadi! Tasdiqlash uchun yana bosing");
            return;
        }
        deleteUntil = 0f;
        accountBusy = true;
        settingsNote.text = L.T("O'chirilmoqda...");
        string error = await PlayerProfile.DeleteAccount();
        if (this == null) return;

        accountBusy = false;
        settingsNote.text = L.T(error ?? "Hisob o'chirildi. O'yinni qayta oching");
    }
}
