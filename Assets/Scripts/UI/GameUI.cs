using System;
using Game.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// O'yin interfeysi: bosh menyu, tepadagi panel (taymer, askar soni, xarita nazorati) va natija ekrani.
/// Hamma elementlar kod bilan yaratiladi, qo'lda sozlash kerak emas. GameSession bilan bir obyektda turadi.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(GameSession))]
public sealed class GameUI : MonoBehaviour
{
    [SerializeField] private string gameTitle = "HUDUDLAR JANGI";

    private static readonly Color PanelColor = new Color(0.04f, 0.08f, 0.18f, 0.92f);
    private static readonly Color DimColor = new Color(0.02f, 0.05f, 0.12f, 0.80f);
    private static readonly Color ButtonColor = new Color(0.20f, 0.55f, 0.95f, 1f);
    private static readonly Color SecondButtonColor = new Color(0.30f, 0.36f, 0.50f, 1f);

    private GameSession session;
    private Font font;

    private RectTransform safeRoot;
    private GameObject hud;
    private GameObject menu;
    private GameObject result;
    private GameObject profile;
    private Text coinsText;
    private Text[] upgradeTexts;
    private Button[] upgradeButtons;
    private GameObject shop;
    private Text shopCoins;
    private readonly Button[] shopButtons = new Button[2];
    private readonly Button[] weaponButtons = new Button[2];
    private static readonly string[] WeaponNames = { "Tank", "Raketa" };

    private Text timerText;
    private Text soldiersText;
    private Text toastText;
    private Text percentText;
    private Text resultTitle;
    private Text resultInfo;
    private Text playButtonText;
    private GameObject newGameButton;
    private GameObject levels;
    private GameObject nextButton;
    private Button[] levelButtons;
    private GameObject[] levelLocks;

    private RectTransform barRoot;
    private Image[] barParts;

    private bool matchStarted;
    private Rect appliedSafeArea;

    private void Awake()
    {
        session = GetComponent<GameSession>();
        session.UseExternalHud();
        session.Paused = true;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        EnsureEventSystem();
        BuildCanvas();
    }

    private void Start()
    {
        ShowMenu();
    }

    private void Update()
    {
        ApplySafeArea();

        if (!session.HasMatch)
        {
            return;
        }

        int left = Mathf.CeilToInt(session.SecondsLeft);
        timerText.text = string.Format("{0:00}:{1:00}", left / 60, left % 60);
        soldiersText.text = "Level " + session.Level + "\nAskar: " + session.HumanSoldiers;
        toastText.text = session.ToastText;
        UpdateControlBar();
        UpdateWeaponButtons();

        if (session.IsOver && !menu.activeSelf && !result.activeSelf && !levels.activeSelf && !profile.activeSelf && !shop.activeSelf)
        {
            ShowResult();
        }
    }

    // ------------------------------------------------------------ ekranlar

    private void ShowMenu()
    {
        session.Paused = true;
        bool canContinue = matchStarted && !session.IsOver;
        playButtonText.text = canContinue ? "Davom etish" : "O'ynash";
        newGameButton.SetActive(canContinue);

        levels.SetActive(false);
        profile.SetActive(false);
        shop.SetActive(false);
        menu.SetActive(true);
        result.SetActive(false);
        hud.SetActive(false);
    }

    private void ShowGame()
    {
        matchStarted = true;
        menu.SetActive(false);
        profile.SetActive(false);
        shop.SetActive(false);
        levels.SetActive(false);
        result.SetActive(false);
        hud.SetActive(true);
        session.Paused = false;
    }

    /// <summary>Level tanlash ekrani: ochiqlari ko'k, yopiqlari kulrang va bosilmaydi.</summary>
    private void ShowLevels()
    {
        session.Paused = true;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool open = LevelProgress.IsUnlocked(i + 1);
            levelButtons[i].interactable = open;
            levelButtons[i].targetGraphic.color = open ? ButtonColor : SecondButtonColor;
            levelLocks[i].SetActive(!open);

            // Yopiq levelda raqam kichrayib, qulf ostiga tushadi
            Text label = levelButtons[i].transform.Find("Yozuv").GetComponent<Text>();
            label.fontSize = open ? 64 : 34;
            label.rectTransform.anchoredPosition = new Vector2(0f, open ? 0f : -55f);
        }

        menu.SetActive(false);
        result.SetActive(false);
        hud.SetActive(false);
        levels.SetActive(true);
    }

    private void ShowResult()
    {
        int winner = session.WinnerId;
        nextButton.SetActive(session.HumanWon && session.Level < LevelCatalog.LevelCount);

        if (session.HumanEliminated)
        {
            resultTitle.text = "MAG'LUBIYAT";
        }
        else if (session.HumanWon)
        {
            resultTitle.text = "G'ALABA!";
        }
        else if (winner < 0)
        {
            resultTitle.text = "DURANG";
        }
        else
        {
            resultTitle.text = "MAG'LUBIYAT";
        }

        resultInfo.text = "Sizning hududingiz: " + session.ControlPercent(session.HumanPlayerId) + "%"
            + (session.HumanWon ? "\n+" + PlayerProfile.RewardFor(session.Level) + " tanga" : "");
        result.SetActive(true);
    }

    // ------------------------------------------------------------ tugmalar

    private void OnPlay()
    {
        // Tugallanmagan o'yin bo'lsa davom etadi, aks holda level tanlanadi
        if (matchStarted && !session.IsOver)
        {
            ShowGame();
        }
        else
        {
            ShowLevels();
        }
    }

    private void OnLevel(int number)
    {
        session.StartLevel(number);
        ShowGame();
    }

    private void OnNextLevel()
    {
        OnLevel(session.Level + 1);
    }

    private void OnNewGame()
    {
        session.NewMatch();
        ShowGame();
    }

    // ------------------------------------------------------------ xarita nazorati chizig'i

    /// <summary>Chiziqda har o'yinchining ulushi o'z rangida, qolgani (neytral) kulrang.</summary>
    private void UpdateControlBar()
    {
        int count = session.PlayerCount;
        if (barParts == null || barParts.Length != count)
        {
            if (barParts != null)
            {
                foreach (Image part in barParts)
                {
                    Destroy(part.gameObject);
                }
            }

            barParts = new Image[count];
            for (int i = 0; i < count; i++)
            {
                barParts[i] = CreateImage(barRoot, "Ulush " + i, Color.white);
            }
        }

        float start = 0f;
        string info = string.Empty;
        for (int i = 0; i < count; i++)
        {
            int percent = session.ControlPercent(i);
            float end = start + percent / 100f;
            Color color = session.PlayerColor(i);

            barParts[i].color = color;
            Stretch(barParts[i].rectTransform, new Vector2(start, 0f), new Vector2(end, 1f));
            start = end;

            string name = i == session.HumanPlayerId ? "Siz" : BotName(i);
            info += "<color=#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(color, Color.white, 0.3f)) + ">"
                + name + " " + percent + "%</color>    ";
        }

        percentText.text = info.Trim();
    }

    /// <summary>Qulf rasmi: to'rtburchaklardan yig'iladi, tashqi rasm kerak emas.</summary>
    private static GameObject CreateLock(RectTransform parent)
    {
        Vector2 center = new Vector2(0.5f, 0.5f);
        Color metal = new Color(0.85f, 0.87f, 0.92f, 1f);
        Color gold = new Color(1f, 0.78f, 0.20f, 1f);
        Color hole = new Color(0.20f, 0.15f, 0.05f, 1f);

        RectTransform root = CreateRect(parent, "Qulf");
        Place(root, center, new Vector2(0f, 12f), new Vector2(100f, 110f));

        // tepadagi halqa: ikki yon va bitta tepa tayoqcha
        Place(CreateImage(root, "Chap", metal).rectTransform, center, new Vector2(-23f, 25f), new Vector2(12f, 46f));
        Place(CreateImage(root, "O'ng", metal).rectTransform, center, new Vector2(23f, 25f), new Vector2(12f, 46f));
        Place(CreateImage(root, "Tepa", metal).rectTransform, center, new Vector2(0f, 46f), new Vector2(58f, 12f));

        // tanasi va kalit teshigi
        Place(CreateImage(root, "Tana", gold).rectTransform, center, new Vector2(0f, -17f), new Vector2(84f, 62f));
        Place(CreateImage(root, "Teshik", hole).rectTransform, center, new Vector2(0f, -10f), new Vector2(16f, 16f));
        Place(CreateImage(root, "Tirqish", hole).rectTransform, center, new Vector2(0f, -25f), new Vector2(8f, 20f));

        return root.gameObject;
    }

    private static string BotName(int playerId)
    {
        switch (playerId)
        {
            case 1: return "Ko'k";
            case 2: return "Yashil";
            case 3: return "Sariq";
            default: return "Bot";
        }
    }

    // ------------------------------------------------------------ qurish

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        safeRoot = CreateRect((RectTransform)canvasObject.transform, "Xavfsiz maydon");
        Stretch(safeRoot, Vector2.zero, Vector2.one);

        BuildHud();
        BuildMenu((RectTransform)canvasObject.transform);
        BuildResult((RectTransform)canvasObject.transform);
        BuildLevels((RectTransform)canvasObject.transform);
        BuildProfile((RectTransform)canvasObject.transform);
        BuildShop((RectTransform)canvasObject.transform);
    }

    private void BuildHud()
    {
        RectTransform root = CreateRect(safeRoot, "HUD");
        Stretch(root, Vector2.zero, Vector2.one);
        hud = root.gameObject;

        Image panel = CreateImage(root, "Tepa panel", PanelColor);
        RectTransform top = panel.rectTransform;
        top.anchorMin = new Vector2(0f, 1f);
        top.anchorMax = new Vector2(1f, 1f);
        top.pivot = new Vector2(0.5f, 1f);
        top.anchoredPosition = Vector2.zero;
        top.sizeDelta = new Vector2(0f, 210f);

        timerText = CreateText(top, "Taymer", 64, TextAnchor.MiddleCenter);
        Place(timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -55f), new Vector2(300f, 80f));

        soldiersText = CreateText(top, "Askar soni", 38, TextAnchor.MiddleLeft);
        Place(soldiersText.rectTransform, new Vector2(0f, 1f), new Vector2(180f, -55f), new Vector2(300f, 100f));

        Button menuButton = CreateButton(top, "Menyu tugmasi", "Menyu", SecondButtonColor, 36, ShowMenu);
        Place((RectTransform)menuButton.transform, new Vector2(1f, 1f), new Vector2(-130f, -55f), new Vector2(210f, 80f));

        Image bar = CreateImage(top, "Nazorat chizig'i", new Color(0.55f, 0.58f, 0.65f, 1f));
        barRoot = bar.rectTransform;
        barRoot.anchorMin = new Vector2(0.04f, 1f);
        barRoot.anchorMax = new Vector2(0.96f, 1f);
        barRoot.anchoredPosition = new Vector2(0f, -125f);
        barRoot.sizeDelta = new Vector2(0f, 26f);

        percentText = CreateText(top, "Foizlar", 30, TextAnchor.MiddleCenter);
        Place(percentText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(800f, 50f));

        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            weaponButtons[i] = CreateButton(root, WeaponNames[i], WeaponNames[i], SecondButtonColor, 40, () => session.Select(w));
            Place((RectTransform)weaponButtons[i].transform, new Vector2(0.5f, 0f), new Vector2(i * 440f - 220f, 90f), new Vector2(400f, 110f));
        }

        toastText = CreateText(root, "Xabar", 40, TextAnchor.MiddleCenter);
        toastText.color = new Color(1f, 0.85f, 0.4f, 1f);
        Place(toastText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 200f), new Vector2(900f, 70f));
    }

    private void BuildMenu(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Bosh menyu", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        menu = dim.gameObject;
        Vector2 center = new Vector2(0.5f, 0.5f);
        AddBackground(dim.rectTransform, 0.10f);
        AddGeneral(dim.rectTransform);

        Text title = CreateText(dim.rectTransform, "Sarlavha", 80, TextAnchor.MiddleCenter);
        title.text = gameTitle;
        title.fontSize = 100;
        title.color = new Color(1f, 0.82f, 0.28f, 1f);
        Outline outline = title.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.05f, 0.05f, 0.10f, 1f);
        outline.effectDistance = new Vector2(5f, -5f);
        Place(title.rectTransform, center, new Vector2(0f, 620f), new Vector2(1040f, 260f));

        Button play = CreateButton(dim.rectTransform, "O'ynash tugmasi", "O'ynash", new Color(0.22f, 0.68f, 1f, 1f), 68, OnPlay);
        Place((RectTransform)play.transform, center, new Vector2(0f, -500f), new Vector2(620f, 170f));
        playButtonText = play.GetComponentInChildren<Text>();

        Button fresh = CreateButton(dim.rectTransform, "Yangi o'yin tugmasi", "Yangi o'yin", SecondButtonColor, 48, OnNewGame);
        Place((RectTransform)fresh.transform, center, new Vector2(0f, -670f), new Vector2(560f, 120f));
        newGameButton = fresh.gameObject;

        Button choose = CreateButton(dim.rectTransform, "Levellar tugmasi", "Levellar", SecondButtonColor, 48, ShowLevels);
        Place((RectTransform)choose.transform, center, new Vector2(-350f, -810f), new Vector2(320f, 120f));

        Button me = CreateButton(dim.rectTransform, "Laboratoriya tugmasi", "Laboratoriya", SecondButtonColor, 40, ShowProfile);
        Place((RectTransform)me.transform, center, new Vector2(0f, -810f), new Vector2(320f, 120f));

        Button market = CreateButton(dim.rectTransform, "Shop tugmasi", "Shop", SecondButtonColor, 48, ShowShop);
        Place((RectTransform)market.transform, center, new Vector2(350f, -810f), new Vector2(320f, 120f));
    }

    /// <summary>
    /// Fon rasmi: Assets/Resources/UI/menu_bg. Rasm bo'lmasa, eski qoramtir fon qoladi.
    /// shade - yozuvlar o'qilishi uchun rasm ustidan qoraytirish.
    /// </summary>
    private static void AddBackground(RectTransform parent, float shade)
    {
        Texture2D texture = Resources.Load<Texture2D>("UI/menu_bg");
        if (texture == null)
        {
            return;
        }

        RectTransform rect = CreateRect(parent, "Fon rasmi");
        Stretch(rect, Vector2.zero, Vector2.one);
        RawImage image = rect.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;

        // ekran qanday bo'lmasin, rasm cho'zilmaydi: ortig'i chetdan chiqib turadi
        AspectRatioFitter fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = 9f / 16f;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        Image cover = CreateImage(parent, "Fon soyasi", new Color(0.01f, 0.03f, 0.08f, shade));
        cover.raycastTarget = false;
        Stretch(cover.rectTransform, Vector2.zero, Vector2.one);
    }

    /// <summary>Menyu o'rtasidagi general: Assets/Resources/UI/general (foni shaffof rasm).</summary>
    private static void AddGeneral(RectTransform parent)
    {
        Texture2D texture = Resources.Load<Texture2D>("UI/general");
        if (texture == null)
        {
            return;
        }

        RectTransform rect = CreateRect(parent, "General");
        Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(760f, 860f));
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private void BuildLevels(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Level tanlash", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        levels = dim.gameObject;
        Vector2 center = new Vector2(0.5f, 0.5f);
        AddBackground(dim.rectTransform, 0.60f);

        Text title = CreateText(dim.rectTransform, "Sarlavha", 70, TextAnchor.MiddleCenter);
        title.text = "LEVEL TANLANG";
        Place(title.rectTransform, center, new Vector2(0f, 620f), new Vector2(1000f, 120f));

        // 4 ustun, 5 qator = 20 ta tugma
        levelButtons = new Button[LevelCatalog.LevelCount];
        levelLocks = new GameObject[LevelCatalog.LevelCount];
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int number = i + 1;
            Button button = CreateButton(dim.rectTransform, "Level " + number, number.ToString(), ButtonColor, 64, () => OnLevel(number));
            var position = new Vector2((i % 4 - 1.5f) * 230f, 420f - (i / 4) * 210f);
            Place((RectTransform)button.transform, center, position, new Vector2(190f, 170f));
            levelButtons[i] = button;
            levelLocks[i] = CreateLock((RectTransform)button.transform);
        }

        Button back = CreateButton(dim.rectTransform, "Orqaga tugmasi", "Orqaga", SecondButtonColor, 48, ShowMenu);
        Place((RectTransform)back.transform, center, new Vector2(0f, -650f), new Vector2(560f, 130f));
        levels.SetActive(false);
    }

    // ------------------------------------------------------------ profil

    private void ShowProfile()
    {
        session.Paused = true;
        menu.SetActive(false);
        levels.SetActive(false);
        result.SetActive(false);
        hud.SetActive(false);
        profile.SetActive(true);
        RefreshProfile();
    }

    private void BuildProfile(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Profil", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        profile = dim.gameObject;
        Vector2 center = new Vector2(0.5f, 0.5f);
        AddBackground(dim.rectTransform, 0.70f);

        Text title = CreateText(dim.rectTransform, "Sarlavha", 70, TextAnchor.MiddleCenter);
        title.text = "LABORATORIYA";
        Place(title.rectTransform, center, new Vector2(0f, 620f), new Vector2(1000f, 120f));

        coinsText = CreateText(dim.rectTransform, "Tanga", 52, TextAnchor.MiddleCenter);
        coinsText.color = new Color(1f, 0.82f, 0.28f, 1f);
        Place(coinsText.rectTransform, center, new Vector2(0f, 500f), new Vector2(900f, 80f));

        upgradeTexts = new Text[4];
        upgradeButtons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            var upgrade = (PlayerProfile.Upgrade)i;
            float y = 370f - i * 240f;

            upgradeTexts[i] = CreateText(dim.rectTransform, "Ma'lumot " + i, 44, TextAnchor.MiddleCenter);
            Place(upgradeTexts[i].rectTransform, center, new Vector2(0f, y), new Vector2(1000f, 120f));

            upgradeButtons[i] = CreateButton(dim.rectTransform, "Sotib olish " + i, "", ButtonColor, 48, () =>
            {
                if (PlayerProfile.TryBuy(upgrade)) RefreshProfile();
            });
            Place((RectTransform)upgradeButtons[i].transform, center, new Vector2(0f, y - 100f), new Vector2(560f, 90f));
        }

        Button back = CreateButton(dim.rectTransform, "Orqaga tugmasi", "Orqaga", SecondButtonColor, 48, ShowMenu);
        Place((RectTransform)back.transform, center, new Vector2(0f, -650f), new Vector2(560f, 130f));
        profile.SetActive(false);
    }

    private void RefreshProfile()
    {
        coinsText.text = "Tanga: " + PlayerProfile.Coins;

        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            var upgrade = (PlayerProfile.Upgrade)i;
            int level = PlayerProfile.LevelOf(upgrade);
            string info;
            switch (upgrade)
            {
                case PlayerProfile.Upgrade.Speed: info = "Askar tezligi: +" + Mathf.RoundToInt(level * PlayerProfile.SpeedStep * 100f) + "%"; break;
                case PlayerProfile.Upgrade.StartHp: info = "Boshlang'ich askar: +" + level; break;
                case PlayerProfile.Upgrade.Tank: info = "Tank kuchi: " + PlayerProfile.DamageOf(PlayerProfile.Weapon.Tank); break;
                default: info = "Raketa kuchi: " + PlayerProfile.DamageOf(PlayerProfile.Weapon.Rocket); break;
            }
            upgradeTexts[i].text = info + "\nDaraja " + level + "/" + PlayerProfile.MaxLevel;

            bool max = level >= PlayerProfile.MaxLevel;
            bool open = PlayerProfile.IsOpen(upgrade);
            bool canBuy = open && !max && (PlayerProfile.TestMode || PlayerProfile.Coins >= PlayerProfile.PriceOf(upgrade));
            upgradeButtons[i].interactable = canBuy;
            upgradeButtons[i].targetGraphic.color = canBuy ? ButtonColor : SecondButtonColor;
            upgradeButtons[i].GetComponentInChildren<Text>().text =
                !open ? "Yopiq" : max ? "To'liq" : PlayerProfile.TestMode ? "Bepul (sinov)" : PlayerProfile.PriceOf(upgrade) + " tanga";
        }
    }

    // ------------------------------------------------------------ shop va qurol tugmalari

    private void ShowShop()
    {
        session.Paused = true;
        menu.SetActive(false);
        shop.SetActive(true);
        RefreshShop();
    }

    private void BuildShop(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Shop", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        shop = dim.gameObject;
        Vector2 center = new Vector2(0.5f, 0.5f);
        AddBackground(dim.rectTransform, 0.70f);

        shopCoins = CreateText(dim.rectTransform, "Tanga", 60, TextAnchor.MiddleCenter);
        Place(shopCoins.rectTransform, center, new Vector2(0f, 500f), new Vector2(900f, 100f));

        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            shopButtons[i] = CreateButton(dim.rectTransform, WeaponNames[i], "", ButtonColor, 44, () =>
            {
                if (PlayerProfile.TryBuyAmmo(w)) RefreshShop();
            });
            Place((RectTransform)shopButtons[i].transform, center, new Vector2(0f, 200f - i * 220f), new Vector2(800f, 160f));
        }

        Button back = CreateButton(dim.rectTransform, "Orqaga tugmasi", "Orqaga", SecondButtonColor, 48, ShowMenu);
        Place((RectTransform)back.transform, center, new Vector2(0f, -650f), new Vector2(560f, 130f));
        shop.SetActive(false);
    }

    private void RefreshShop()
    {
        shopCoins.text = "SHOP  |  Tanga: " + PlayerProfile.Coins;
        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            shopButtons[i].interactable = PlayerProfile.IsOpen(w);
            shopButtons[i].GetComponentInChildren<Text>().text = !PlayerProfile.IsOpen(w)
                ? WeaponNames[i] + ": yopiq"
                : PlayerProfile.TestMode
                    ? WeaponNames[i] + ": cheksiz (sinov)"
                    : WeaponNames[i] + " +1: " + PlayerProfile.AmmoPrice(w) + " tanga (bor: " + PlayerProfile.Ammo(w) + ")";
        }
    }

    private void UpdateWeaponButtons()
    {
        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            float wait = session.Cooldown(w);
            weaponButtons[i].interactable = PlayerProfile.IsOpen(w) && PlayerProfile.HasAmmo(w) && wait <= 0f;
            weaponButtons[i].targetGraphic.color = session.Selected == w ? ButtonColor : SecondButtonColor;
            weaponButtons[i].GetComponentInChildren<Text>().text = wait > 0f
                ? WeaponNames[i] + " " + Mathf.CeilToInt(wait) + " s"
                : PlayerProfile.TestMode ? WeaponNames[i] : WeaponNames[i] + " (" + PlayerProfile.Ammo(w) + ")";
        }
    }

    private void BuildResult(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Natija ekrani", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        result = dim.gameObject;
        Vector2 center = new Vector2(0.5f, 0.5f);

        resultTitle = CreateText(dim.rectTransform, "Natija", 100, TextAnchor.MiddleCenter);
        Place(resultTitle.rectTransform, center, new Vector2(0f, 320f), new Vector2(1000f, 160f));

        resultInfo = CreateText(dim.rectTransform, "Ma'lumot", 44, TextAnchor.MiddleCenter);
        Place(resultInfo.rectTransform, center, new Vector2(0f, 180f), new Vector2(900f, 80f));

        Button again = CreateButton(dim.rectTransform, "Qayta o'ynash tugmasi", "Qayta o'ynash", ButtonColor, 52, OnNewGame);
        Place((RectTransform)again.transform, center, new Vector2(0f, 0f), new Vector2(560f, 140f));

        Button back = CreateButton(dim.rectTransform, "Menyuga tugmasi", "Levellar", SecondButtonColor, 48, ShowLevels);
        Place((RectTransform)back.transform, center, new Vector2(0f, -170f), new Vector2(560f, 130f));

        Button next = CreateButton(dim.rectTransform, "Keyingi level tugmasi", "Keyingi level", ButtonColor, 52, OnNextLevel);
        Place((RectTransform)next.transform, center, new Vector2(0f, -340f), new Vector2(560f, 140f));
        nextButton = next.gameObject;
    }

    // ------------------------------------------------------------ yordamchilar

    /// <summary>Telefonning "o'yiq" joyi (notch) panelni yopib qo'ymasligi uchun.</summary>
    private void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        if (safe == appliedSafeArea || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        appliedSafeArea = safe;
        Stretch(
            safeRoot,
            new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height),
            new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));
    }

    /// <summary>Tugmalar ishlashi uchun EventSystem. Input System o'rnatilgan bo'lsa, uning moduli olinadi.</summary>
    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        Type moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (moduleType != null)
        {
            Component module = go.AddComponent(moduleType);
            var assign = moduleType.GetMethod("AssignDefaultActions");
            if (assign != null)
            {
                assign.Invoke(module, null);
            }

            return;
        }
#endif
        go.AddComponent<StandaloneInputModule>();
    }

    private static Sprite roundedSprite;

    /// <summary>Yumaloq burchakli sprite'ni kod bilan yasaydi (tashqi rasm kerak emas).</summary>
    private static Sprite RoundedSprite()
    {
        if (roundedSprite != null)
        {
            return roundedSprite;
        }

        const int size = 96;
        const float radius = 32f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = px - Mathf.Clamp(px, radius, size - radius);
                float dy = py - Mathf.Clamp(py, radius, size - radius);
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                // pastdan tepaga yengil yorug'lik
                float light = Mathf.Lerp(0.82f, 1f, py / size);
                texture.SetPixel(x, y, new Color(light, light, light, alpha));
            }
        }

        texture.Apply();
        roundedSprite = Sprite.Create(
            texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        return roundedSprite;
    }

    private static RectTransform CreateRect(RectTransform parent, string objectName)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static Image CreateImage(RectTransform parent, string objectName, Color color)
    {
        Image image = CreateRect(parent, objectName).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text CreateText(RectTransform parent, string objectName, int size, TextAnchor alignment)
    {
        Text text = CreateRect(parent, objectName).gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private Button CreateButton(
        RectTransform parent, string objectName, string label, Color color, int size,
        UnityEngine.Events.UnityAction onClick)
    {
        Image image = CreateImage(parent, objectName, color);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        image.sprite = RoundedSprite();
        image.type = Image.Type.Sliced;
        button.targetGraphic = image;

        // Tugma ostida soya
        Shadow shadow = image.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
        shadow.effectDistance = new Vector2(0f, -8f);
        button.onClick.AddListener(onClick);

        Text text = CreateText(image.rectTransform, "Yozuv", size, TextAnchor.MiddleCenter);
        text.text = label;
        Stretch(text.rectTransform, Vector2.zero, Vector2.one);
        return button;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}