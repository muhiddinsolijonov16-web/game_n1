using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Jang paytidagi ko'rinish: taymer, askar soni, xarita nazorati va qurol tanlash.
public sealed partial class GameUI
{
    private GameObject hud;
    private Text timerText;
    private Text levelText;
    private Text soldiersText;
    private Text percentText;
    private Text toastText;
    private RectTransform barRoot;
    private Image[] barParts;
    private Button selector;
    private GameObject selectorMenu;
    private string selectorArt = "sel_soldier";
    private readonly Button[] weaponButtons = new Button[2];

    private void BuildHud()
    {
        RectTransform root = UIKit.Node(safeRoot, "HUD");
        UIKit.Stretch(root);
        hud = root.gameObject;

        Image panel = UIKit.Panel(root, "panel");
        RectTransform top = panel.rectTransform;
        top.anchorMin = new Vector2(0f, 1f);
        top.anchorMax = new Vector2(1f, 1f);
        top.pivot = new Vector2(0.5f, 1f);
        top.anchoredPosition = Vector2.zero;
        top.sizeDelta = new Vector2(-12f, 216f);

        timerText = UIKit.Label(top, "", 64);
        UIKit.Top(timerText.rectTransform, 0f, 62f, 300f, 80f);
        levelText = UIKit.Fit(UIKit.Label(top, "", 38, TextAnchor.MiddleLeft));
        UIKit.Place(levelText.rectTransform, new Vector2(0f, 1f), 180f, -42f, 300f, 46f);
        soldiersText = UIKit.Fit(UIKit.Label(top, "", 34, TextAnchor.MiddleLeft));
        soldiersText.color = UIKit.Gold;
        UIKit.Place(soldiersText.rectTransform, new Vector2(0f, 1f), 180f, -88f, 300f, 42f);

        Button menuButton = UIKit.TextButton(top, "btn_dark", L.T("Menyu"), 36, ShowMenu);
        UIKit.Place((RectTransform)menuButton.transform, new Vector2(1f, 1f), -128f, -62f, 210f, 84f);

        Image bar = UIKit.Box(top, "Nazorat chizig'i", new Color(0.55f, 0.58f, 0.65f, 1f));
        barRoot = bar.rectTransform;
        barRoot.anchorMin = new Vector2(0.04f, 1f);
        barRoot.anchorMax = new Vector2(0.96f, 1f);
        barRoot.anchoredPosition = new Vector2(0f, -135f);
        barRoot.sizeDelta = new Vector2(0f, 26f);

        percentText = UIKit.Fit(UIKit.Label(top, "", 30));
        UIKit.Top(percentText.rectTransform, 0f, 178f, 1000f, 46f);
        barParts = null;

        BuildSelector(root);

        toastText = UIKit.Label(root, "", 40);
        toastText.color = UIKit.Gold;
        UIKit.Place(toastText.rectTransform, new Vector2(0.5f, 0f), 0f, 500f, 1000f, 100f);
        hud.SetActive(false);
    }

    // Pastdagi tanlash doirasi: bosilsa askar, tank va raketa chiqadi
    private void BuildSelector(RectTransform root)
    {
        selectorArt = "sel_soldier";
        selector = RoundButton(root, "sel_soldier", 0f, 140f, 220f,
            () => selectorMenu.SetActive(!selectorMenu.activeSelf));

        RectTransform menuRoot = UIKit.Node(root, "Tanlovlar");
        UIKit.Stretch(menuRoot);
        selectorMenu = menuRoot.gameObject;

        RoundButton(menuRoot, "sel_soldier", -230f, 360f, 180f, () =>
        {
            session.Disarm();
            selectorMenu.SetActive(false);
        });

        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            weaponButtons[i] = RoundButton(menuRoot, i == 0 ? "sel_tank" : "sel_rocket", i * 230f, 360f, 180f, () =>
            {
                if (session.Armed != w) session.ToggleArmed(w);
                selectorMenu.SetActive(false);
            });
            // belgini to'g'ridan-to'g'ri nishonga sudrash ham mumkin
            weaponButtons[i].gameObject.AddComponent<WeaponDrag>().Init(session, w);
        }

        selectorMenu.SetActive(false);
    }

    private Button RoundButton(RectTransform parent, string art, float x, float y, float size,
        UnityEngine.Events.UnityAction onClick)
    {
        Image image = UIKit.Box(parent, art, Color.white);
        image.sprite = UIKit.Art(art);
        UIKit.Place(image.rectTransform, new Vector2(0.5f, 0f), x, y, size, size);
        return UIKit.Clickable(image, onClick);
    }

    private void UpdateHud()
    {
        int left = Mathf.CeilToInt(session.SecondsLeft);
        timerText.text = string.Format("{0:00}:{1:00}", left / 60, left % 60);
        levelText.text = session.IsOnlineMatch ? "Online" : L.F("Level {0}", session.Level);
        soldiersText.text = L.F("Askar: {0}", session.HumanSoldiers);
        toastText.text = session.ToastText;
        UpdateControlBar();
        UpdateWeaponButtons();
    }

    // Chiziqda har o'yinchining ulushi o'z rangida, qolgani (neytral) kulrang
    private void UpdateControlBar()
    {
        int count = session.PlayerCount;
        if (barParts == null || barParts.Length != count)
        {
            if (barParts != null)
                foreach (Image part in barParts) Destroy(part.gameObject);

            barParts = new Image[count];
            for (int i = 0; i < count; i++) barParts[i] = UIKit.Box(barRoot, "Ulush " + i, Color.white);
        }

        float start = 0f;
        string info = string.Empty;
        for (int i = 0; i < count; i++)
        {
            int percent = session.ControlPercent(i);
            float end = start + percent / 100f;
            Color color = session.PlayerColor(i);

            barParts[i].color = color;
            UIKit.Anchors(barParts[i].rectTransform, new Vector2(start, 0f), new Vector2(end, 1f));
            start = end;

            string name = i == session.HumanPlayerId ? L.T("Siz")
                : session.IsOnlineMatch ? ShortName(session.NameOf(i)) : BotName(i);
            info += "<color=#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(color, Color.white, 0.3f)) + ">"
                + name + " " + percent + "%</color>    ";
        }

        percentText.text = info.Trim();
    }

    // burchakli qavslar olib tashlanadi: ism matn rangini buzmasin
    private static string ShortName(string name)
    {
        name = name.Replace("<", "").Replace(">", "");
        return name.Length > 9 ? name.Substring(0, 8) + "…" : name;
    }

    // nom xaritadagi rangga mos bo'lsin (skin tanlanganda botlar rangi almashadi)
    private static string BotName(int playerId)
    {
        int color = PlayerProfile.ColorIndexOf(playerId);
        return color >= 0 && color < PlayerProfile.SkinNames.Length ? L.T(PlayerProfile.SkinNames[color]) : L.T("Bot");
    }

    private void UpdateWeaponButtons()
    {
        // doirada hozir tanlangan narsa turadi, odatda askar
        string art = !session.Armed.HasValue ? "sel_soldier"
            : session.Armed.Value == PlayerProfile.Weapon.Tank ? "sel_tank" : "sel_rocket";
        if (art != selectorArt)
        {
            selectorArt = art;
            ((Image)selector.targetGraphic).sprite = UIKit.Art(art);
        }

        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            weaponButtons[i].interactable = PlayerProfile.IsOpen(w) && PlayerProfile.HasAmmo(w);
        }
    }
}
