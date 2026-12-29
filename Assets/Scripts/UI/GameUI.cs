using System;
using Game.Core;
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
public sealed partial class GameUI : MonoBehaviour
{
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
    private Text shopGems;
    private readonly Image[] skinCards = new Image[9];
    private readonly Text[] skinTexts = new Text[9];
    private readonly Image[] skinCoins = new Image[9];
    private readonly Button[] weaponButtons = new Button[2];
    private Button selector;
    private GameObject selectorMenu;
    private string selectorArt = "sel_soldier";
    private static readonly string[] WeaponNames = { "Tank", "Raketa" };

    private Text timerText;
    private Text soldiersText;
    private Text toastText;
    private Text percentText;
    private Text resultTitle;
    private Text resultInfo;
    private GameObject levelsButton;
    private GameObject settings;
    private Text menuCoinText;
    private Text menuGemText;
    private GameObject levels;
    private GameObject nextButton;
    private Image resultPanel;
    private GameObject fireworks;
    private Text resultReward;
    private readonly Image[] upgradeCoins = new Image[4];
    private Button againButton;
    private Button levelsResultButton;
    private Button[] levelButtons;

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
        UpdateOnline();

        if (!session.HasMatch)
        {
            return;
        }

        int left = Mathf.CeilToInt(session.SecondsLeft);
        timerText.text = string.Format("{0:00}:{1:00}", left / 60, left % 60);
        soldiersText.text = (session.IsOnlineMatch ? "Online" : "Level " + session.Level) + "\nAskar: " + session.HumanSoldiers;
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
        // online o'yindan menyuga chiqish = o'yinni tark etish
        if (session.Online != GameSession.OnlineState.Off)
        {
            session.LeaveOnline();
            matchStarted = false;
        }
        search.SetActive(false);
        session.Paused = true;
        GameAudio.MenuMusic();
        bool canContinue = matchStarted && !session.IsOver;
        levelsButton.SetActive(canContinue);
        settings.SetActive(false);
        RefreshBalance();
        SyncEconomy();

        levels.SetActive(false);
        profile.SetActive(false);
        shop.SetActive(false);
        menu.SetActive(true);
        result.SetActive(false);
        hud.SetActive(false);
    }

    private void ShowGame()
    {
        selectorMenu.SetActive(false);
        matchStarted = true;
        menu.SetActive(false);
        profile.SetActive(false);
        shop.SetActive(false);
        levels.SetActive(false);
        result.SetActive(false);
        hud.SetActive(true);
        session.Paused = false;
        GameAudio.BattleMusic();
    }

    /// <summary>Level tanlash ekrani: joriy level sariq, yopiqlari qulflangan.</summary>
    private void ShowLevels()
    {
        if (session.Online != GameSession.OnlineState.Off)
        {
            ShowMenu();
            return;
        }

        session.Paused = true;
        GameAudio.MenuMusic();
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool open = LevelProgress.IsUnlocked(i + 1);
            bool current = i + 1 == LevelProgress.Unlocked;
            levelButtons[i].interactable = open;
            ((Image)levelButtons[i].targetGraphic).sprite =
                ArtSprite(!open ? "lvl_locked" : current ? "lvl_current" : "lvl_open");

            // yopiq plitkada raqam o'rniga qulf ko'rinadi
            int next = levelButtons[i].transform.GetSiblingIndex() + 1;
            levelButtons[i].transform.parent.GetChild(next).gameObject.SetActive(open);
        }

        menu.SetActive(false);
        result.SetActive(false);
        hud.SetActive(false);
        levels.SetActive(true);
    }

    private void ShowResult()
    {
        int winner = session.WinnerId;
        nextButton.SetActive(!session.IsOnlineMatch && session.HumanWon && session.Level < LevelCatalog.LevelCount);
        levelsResultButton.GetComponentInChildren<Text>(true).text = session.IsOnlineMatch ? "Menyu" : "Levellar";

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

        resultInfo.text = "Sizning hududingiz: " + session.ControlPercent(session.HumanPlayerId) + "%";
        if (session.IsOnlineMatch)
            resultInfo.text += "\nReyting: " + session.OnlineRatingChange.ToString("+0;-0;0");
        int reward = session.IsOnlineMatch ? session.OnlineCoins : PlayerProfile.LastWinReward;
        resultReward.gameObject.SetActive(session.HumanWon && reward > 0);
        resultReward.text = "+" + reward;
        // g'alabada oltin oyna, aks holda qizil
        resultPanel.sprite = ArtSprite(session.HumanWon && !session.HumanEliminated ? "res_win" : "res_lose");

        // "Keyingi level" bo'lmasa, qolgan tugmalar o'rtaga suriladi
        bool hasNext = nextButton.activeSelf;
        ((RectTransform)nextButton.transform).anchoredPosition = new Vector2(0f, -60f);
        ((RectTransform)againButton.transform).anchoredPosition = new Vector2(0f, hasNext ? -215f : -110f);
        ((RectTransform)levelsResultButton.transform).anchoredPosition = new Vector2(0f, hasNext ? -370f : -280f);
        ((Image)againButton.targetGraphic).sprite = ArtSprite(hasNext ? "res_blue" : "res_gold");
        result.SetActive(true);
        GameAudio.StopMusic();
        if (session.HumanWon && !session.HumanEliminated)
        {
            GameAudio.Play("win");
            GameAudio.Play("firework");
        }
        fireworks.SetActive(session.HumanWon && !session.HumanEliminated);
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
        if (session.IsOnlineMatch)
        {
            OnOnline(session.OnlineSize);
            return;
        }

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

            string name = i == session.HumanPlayerId ? "Siz" : session.IsOnlineMatch ? ShortName(session.NameOf(i)) : BotName(i);
            info += "<color=#" + ColorUtility.ToHtmlStringRGB(Color.Lerp(color, Color.white, 0.3f)) + ">"
                + name + " " + percent + "%</color>    ";
        }

        percentText.text = info.Trim();
    }

    /// <summary>Qulf rasmi: to'rtburchaklardan yig'iladi, tashqi rasm kerak emas.</summary>
    private static string ShortName(string name)
    {
        return name.Length > 9 ? name.Substring(0, 8) + "…" : name;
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
        BuildSearch((RectTransform)canvasObject.transform);
        BuildAccount((RectTransform)canvasObject.transform);

        // hamma tugmalarga bosilish ovozi (sozlamalar oynasi o'zinikini chaladi)
        foreach (Button b in canvasObject.GetComponentsInChildren<Button>(true))
        {
            if (!b.transform.IsChildOf(settings.transform))
            {
                b.onClick.AddListener(GameAudio.Click);
            }
        }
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
        Place(percentText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(1040f, 50f));
        // 4 o'yinchining ismi sig'masa, shrift o'zi kichrayadi
        percentText.resizeTextForBestFit = true;
        percentText.resizeTextMinSize = 20;
        percentText.resizeTextMaxSize = 30;

        BuildSelector(root);

        toastText = CreateText(root, "Xabar", 40, TextAnchor.MiddleCenter);
        toastText.color = new Color(1f, 0.85f, 0.4f, 1f);
        Place(toastText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 500f), new Vector2(1000f, 70f));
    }

    // Pastdagi tanlash doirasi: bosilsa askar, tank va raketa chiqadi
    private void BuildSelector(RectTransform root)
    {
        selector = RoundButton(root, "Tanlash", "sel_soldier", new Vector2(0f, 140f), 220f,
            () => selectorMenu.SetActive(!selectorMenu.activeSelf));

        RectTransform menuRoot = CreateRect(root, "Tanlovlar");
        Stretch(menuRoot, Vector2.zero, Vector2.one);
        selectorMenu = menuRoot.gameObject;

        RoundButton(menuRoot, "Askar", "sel_soldier", new Vector2(-230f, 360f), 180f, () =>
        {
            session.Disarm();
            selectorMenu.SetActive(false);
        });

        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            weaponButtons[i] = RoundButton(menuRoot, WeaponNames[i], i == 0 ? "sel_tank" : "sel_rocket",
                new Vector2(i * 230f, 360f), 180f, () =>
                {
                    if (session.Armed != w) session.ToggleArmed(w);
                    selectorMenu.SetActive(false);
                });
            // belgini to'g'ridan-to'g'ri nishonga sudrash ham mumkin
            weaponButtons[i].gameObject.AddComponent<WeaponDrag>().Init(session, w);
        }

        selectorMenu.SetActive(false);
    }

    private Button RoundButton(
        RectTransform parent, string name, string art, Vector2 position, float size,
        UnityEngine.Events.UnityAction onClick)
    {
        Button button = ArtButton(parent, art, new Vector2(0.5f, 0f), position, size, onClick);
        button.name = name;
        return button;
    }

    private void BuildMenu(RectTransform canvas)
    {
        Image back = CreateImage(canvas, "Bosh menyu", new Color(0.02f, 0.14f, 0.40f, 1f));
        back.raycastTarget = true;
        Stretch(back.rectTransform, Vector2.zero, Vector2.one);
        menu = back.gameObject;
        AddBackground(back.rectTransform, 0f, "UI/main_bg");

        // tugmalar telefonning o'yig'i va pastki chizig'i ostida qolmasin
        RectTransform area = CreateRect(back.rectTransform, "Menyu maydoni");
        Rect safe = Screen.safeArea;
        Stretch(area,
            new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height),
            new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));

        BuildTopBar(area);

        Vector2 bottom = new Vector2(0.5f, 0f);
        ArtButton(area, "btn_play", bottom, new Vector2(0f, 340f), 760f, OnPlay);
        ArtButton(area, "btn_lab", bottom, new Vector2(-180f, 125f), 330f, ShowProfile);
        ArtButton(area, "btn_shop", bottom, new Vector2(180f, 125f), 320f, ShowShop);

        // o'yin to'xtatilgan bo'lsa, level tanlashga qaytish
        Button choose = CreateButton(area, "Levellar tugmasi", "Levellar", SecondButtonColor, 40, ShowLevels);
        Place((RectTransform)choose.transform, bottom, new Vector2(0f, 500f), new Vector2(300f, 80f));
        levelsButton = choose.gameObject;

        BuildOnlineButton(area);
        BuildAccountButton(area);
        settings = SettingsPanel.Build(area, font);
    }

    // Tepadagi panel: tanga, olmos va sozlamalar
    private void BuildTopBar(RectTransform area)
    {
        Vector2 top = new Vector2(0.5f, 1f);

        Button coin = ArtButton(area, "top_coin", top, new Vector2(-300f, -100f), 320f, ShowShop);
        menuCoinText = BarText(coin, new Vector2(0f, 0f));

        Button gem = ArtButton(area, "top_gem", top, new Vector2(60f, -100f), 314f, ShowShop);
        menuGemText = BarText(gem, new Vector2(7f, 0f));

        ArtButton(area, "top_gear", top, new Vector2(440f, -100f), 120f, () => settings.SetActive(true));
    }

    private Text BarText(Button owner, Vector2 offset)
    {
        Text text = CreateText((RectTransform)owner.transform, "Yozuv", 40, TextAnchor.MiddleCenter);
        Place(text.rectTransform, new Vector2(0.5f, 0.5f), offset, new Vector2(140f, 60f));
        return text;
    }

    // Rasmli tugma: Assets/Resources/UI/<nom>. Balandlik rasm nisbatidan olinadi
    private Button ArtButton(
        RectTransform parent, string art, Vector2 anchor, Vector2 position, float width,
        UnityEngine.Events.UnityAction onClick)
    {
        Image image = CreateImage(parent, art, Color.white);
        image.raycastTarget = true;
        float ratio = 0.4f;
        Texture2D texture = Resources.Load<Texture2D>("UI/" + art);
        if (texture != null)
        {
            image.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            ratio = (float)texture.height / texture.width;
        }

        Place(image.rectTransform, anchor, position, new Vector2(width, width * ratio));
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        return button;
    }

    /// <summary>
    /// Fon rasmi: Assets/Resources/UI/menu_bg. Rasm bo'lmasa, eski qoramtir fon qoladi.
    /// shade - yozuvlar o'qilishi uchun rasm ustidan qoraytirish.
    /// </summary>
    private static void AddBackground(RectTransform parent, float shade, string path = "UI/menu_bg")
    {
        Texture2D texture = Resources.Load<Texture2D>(path);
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

    private static Sprite ArtSprite(string art)
    {
        Texture2D texture = Resources.Load<Texture2D>("UI/" + art);
        return texture == null
            ? null
            : Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
    }

    private void BuildLevels(RectTransform canvas)
    {
        var size = new Vector2(655f, 1199f);
        RectTransform page = ArtScreen(canvas, "Level tanlash", "lvl_bg", size, out levels);

        // 4 ustun, 5 qator = 20 ta plitka
        levelButtons = new Button[LevelCatalog.LevelCount];
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int number = i + 1;
            var box = new Rect(40f + (i % 4) * 148f, 250f + (i / 4) * 155f, 130f, 130f);
            Button button = HotSpot(page, "Level " + number, size, box, () => OnLevel(number));
            button.targetGraphic.color = Color.white;
            ArtText(page, size, box, 70, TextAnchor.MiddleCenter).text = number.ToString();
            levelButtons[i] = button;
        }

        var backBox = new Rect(116f, 1040f, 424f, 96f);
        Button back = HotSpot(page, "Orqaga tugmasi", size, backBox, ShowMenu);
        back.targetGraphic.color = Color.white;
        ((Image)back.targetGraphic).sprite = ArtSprite("lvl_back");
        ArtText(page, size, backBox, 56, TextAnchor.MiddleCenter).text = "Orqaga";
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
        labNote.text = string.Empty;
        SyncEconomy();
    }

    // Rasm ustiga yozuv va tugma qo'yiladi: koordinatalar rasm pikselida beriladi
    private RectTransform ArtScreen(RectTransform canvas, string name, string art, Vector2 size, out GameObject screen)
    {
        Image back = CreateImage(canvas, name, new Color(0.02f, 0.14f, 0.40f, 1f));
        back.raycastTarget = true;
        Stretch(back.rectTransform, Vector2.zero, Vector2.one);
        screen = back.gameObject;

        RectTransform page = CreateRect(back.rectTransform, "Sahifa");
        Stretch(page, Vector2.zero, Vector2.one);
        RawImage image = page.gameObject.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>("UI/" + art);
        image.raycastTarget = false;
        AspectRatioFitter fitter = page.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = size.x / size.y;
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        return page;
    }

    // box: chap, tepa, eni, bo'yi (rasm pikselida)
    private static void PlaceOnArt(RectTransform rect, Vector2 size, Rect box)
    {
        Stretch(rect,
            new Vector2(box.x / size.x, 1f - (box.y + box.height) / size.y),
            new Vector2((box.x + box.width) / size.x, 1f - box.y / size.y));
    }

    // Rasmdagi tugma ustiga ko'rinmas bosiladigan joy
    private Button HotSpot(RectTransform page, string name, Vector2 size, Rect box, UnityEngine.Events.UnityAction onClick)
    {
        Image image = CreateImage(page, name, Color.clear);
        image.raycastTarget = true;
        PlaceOnArt(image.rectTransform, size, box);
        Button button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);
        return button;
    }

    private Text ArtText(RectTransform page, Vector2 size, Rect box, int fontSize, TextAnchor anchor)
    {
        Text text = CreateText(page, "Yozuv", fontSize, anchor);
        PlaceOnArt(text.rectTransform, size, box);
        text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        return text;
    }

    private Image CoinIcon(RectTransform parent, float size)
    {
        Image icon = CreateImage(parent, "Tanga belgisi", Color.white);
        icon.sprite = ArtSprite("coin");
        icon.preserveAspect = true;
        Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        return icon;
    }

    // Ikki qatorli yozuvning pastki qatori oxiriga tangani qo'yadi
    private static void CoinAfterLastLine(Text text, Image icon, bool visible)
    {
        icon.gameObject.SetActive(visible);
        if (!visible) return;

        string full = text.text;
        text.text = full.Substring(full.IndexOf('\n') + 1).Replace("</color>", "").Replace("<color=#7CFC3A>", "").Replace("<color=#FFD24A>", "");
        float width = text.preferredWidth;
        text.text = full;

        RectTransform rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(width + 32f, -23f);
    }

    // Ekran tepasidagi balans: raqam va yonida tanga
    private Text CoinBalance(RectTransform page, Vector2 size, float top)
    {
        Text text = ArtText(page, size, new Rect(30f, top, 550f, 40f), 44, TextAnchor.MiddleRight);
        text.color = new Color(1f, 0.82f, 0.28f, 1f);
        PlaceOnArt(CoinIcon(page, 0f).rectTransform, size, new Rect(586f, top, 40f, 40f));
        return text;
    }

    private void BuildProfile(RectTransform canvas)
    {
        var size = new Vector2(655f, 1199f);
        RectTransform page = ArtScreen(canvas, "Profil", "lab_bg", size, out profile);

        coinsText = CoinBalance(page, size, 506f);

        upgradeTexts = new Text[4];
        upgradeButtons = new Button[4];
        for (int i = 0; i < 4; i++)
        {
            var upgrade = (PlayerProfile.Upgrade)i;
            float top = 552f + i * 112.5f;
            upgradeButtons[i] = HotSpot(page, "Sotib olish " + i, size, new Rect(32f, top, 582f, 108f),
                () => OnBuyUpgrade(upgrade));
            upgradeTexts[i] = ArtText(page, size, new Rect(228f, top + 14f, 300f, 80f), 40, TextAnchor.MiddleLeft);
            upgradeCoins[i] = CoinIcon(upgradeTexts[i].rectTransform, 40f);
        }

        ArtText(page, size, new Rect(285f, 1046f, 185f, 58f), 56, TextAnchor.MiddleCenter).text =
            "<color=#101826>Orqaga</color>";
        HotSpot(page, "Orqaga tugmasi", size, new Rect(116f, 1010f, 424f, 128f), ShowMenu);
        labNote = ArtText(page, size, new Rect(30f, 1140f, 595f, 45f), 30, TextAnchor.MiddleCenter);
        profile.SetActive(false);
    }

    private void RefreshProfile()
    {
        coinsText.text = PlayerProfile.Coins.ToString();

        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            var upgrade = (PlayerProfile.Upgrade)i;
            int level = PlayerProfile.LevelOf(upgrade);
            string info;
            switch (upgrade)
            {
                case PlayerProfile.Upgrade.Speed: info = "Askar tezligi\n<color=#7CFC3A>+" + Mathf.RoundToInt(level * PlayerProfile.SpeedStep * 100f) + "%"; break;
                case PlayerProfile.Upgrade.StartHp: info = "Boshlang'ich askarlar\n<color=#7CFC3A>+" + level; break;
                case PlayerProfile.Upgrade.Tank: info = "Tank kuchi\n<color=#7CFC3A>" + PlayerProfile.DamageOf(PlayerProfile.Weapon.Tank); break;
                default: info = "Raketa kuchi\n<color=#7CFC3A>" + PlayerProfile.DamageOf(PlayerProfile.Weapon.Rocket); break;
            }

            bool max = level >= PlayerProfile.MaxLevel;
            bool open = PlayerProfile.IsOpen(upgrade);
            bool canBuy = open && !max && PlayerProfile.Coins >= PlayerProfile.PriceOf(upgrade);
            string state = !open ? "Yopiq" : max ? "To'liq" : PlayerProfile.PriceOf(upgrade).ToString();

            upgradeTexts[i].text = info + "  " + level + "/" + PlayerProfile.MaxLevel + "</color>  " + state;
            CoinAfterLastLine(upgradeTexts[i], upgradeCoins[i], open && !max);
            upgradeButtons[i].interactable = canBuy;
            upgradeButtons[i].targetGraphic.color = canBuy || max ? Color.clear : new Color(0f, 0f, 0f, 0.45f);
        }
    }

    // ------------------------------------------------------------ shop va qurol tugmalari

    private void ShowShop()
    {
        session.Paused = true;
        menu.SetActive(false);
        shop.SetActive(true);
        RefreshShop();
        shopNote.text = string.Empty;
        SyncEconomy();
    }

    // Do'kon: 9 ta skin (3 x 3)
    private void BuildShop(RectTransform canvas)
    {
        var size = new Vector2(655f, 1199f);
        RectTransform page = ArtScreen(canvas, "Shop", "shop_bg", size, out shop);

        // rasmdagi eski qatorlarni yopadigan panel
        Image panel = CreateImage(page, "Panel", new Color(0.04f, 0.10f, 0.24f, 0.97f));
        PlaceOnArt(panel.rectTransform, size, new Rect(14f, 146f, 627f, 850f));

        shopGems = ArtText(page, size, new Rect(34f, 156f, 300f, 40f), 40, TextAnchor.MiddleLeft);
        shopGems.color = new Color(0.45f, 0.90f, 1f, 1f);
        shopCoins = CoinBalance(page, size, 156f);

        for (int i = 0; i < PlayerProfile.SkinNames.Length; i++)
        {
            int skin = i;
            float left = 26f + (i % 3) * 204f;
            float top = 208f + (i / 3) * 260f;
            var box = new Rect(left, top, 196f, 250f);

            Button card = HotSpot(page, PlayerProfile.SkinNames[i], size, box, () => OnSkin(skin));
            skinCards[i] = (Image)card.targetGraphic;

            ArtText(page, size, new Rect(left, top + 6f, 196f, 36f), 30, TextAnchor.MiddleCenter).text =
                PlayerProfile.SkinNames[i];

            var picture = CreateRect(page, "Qal'a rasmi");
            PlaceOnArt(picture, size, new Rect(left + 30f, top + 46f, 136f, 147f));
            RawImage image = picture.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Bases/base_" + i);
            image.raycastTarget = false;

            skinTexts[i] = ArtText(page, size, new Rect(left, top + 200f, 196f, 42f), 30, TextAnchor.MiddleCenter);
            skinCoins[i] = CoinIcon(skinTexts[i].rectTransform, 30f);
        }

        HotSpot(page, "Orqaga tugmasi", size, new Rect(116f, 1010f, 424f, 128f), ShowMenu);
        shopNote = ArtText(page, size, new Rect(30f, 1140f, 595f, 45f), 30, TextAnchor.MiddleCenter);
        shop.SetActive(false);
    }

    private void RefreshShop()
    {
        shopCoins.text = PlayerProfile.Coins.ToString();
        shopGems.text = "Olmos: " + PlayerProfile.Gems;

        for (int i = 0; i < PlayerProfile.SkinNames.Length; i++)
        {
            bool selected = PlayerProfile.Skin == i;
            bool bought = PlayerProfile.IsBought(i);
            bool gems = i == PlayerProfile.MilitarySkin;

            string state = selected ? "Tanlangan"
                : bought ? "Tanlash"
                : PlayerProfile.SkinPrice(i) + (gems ? " olmos" : "");
            skinTexts[i].text = state;
            skinTexts[i].color = selected ? new Color(0.49f, 0.99f, 0.23f, 1f)
                : gems && !bought ? shopGems.color : Color.white;
            skinCards[i].color = selected ? new Color(0.85f, 0.65f, 0.10f, 0.75f) : new Color(0f, 0f, 0f, 0.35f);

            // tanga belgisi faqat tangaga sotiladiganlarda
            bool coin = !selected && !bought && !gems;
            skinCoins[i].gameObject.SetActive(coin);
            if (coin)
            {
                RectTransform rect = skinCoins[i].rectTransform;
                rect.anchoredPosition = new Vector2(skinTexts[i].preferredWidth / 2f + 20f, 0f);
            }
        }
    }

    private void UpdateWeaponButtons()
    {
        // doirada hozir tanlangan narsa turadi, odatda askar
        string art = !session.Armed.HasValue ? "sel_soldier"
            : session.Armed.Value == PlayerProfile.Weapon.Tank ? "sel_tank" : "sel_rocket";
        if (art != selectorArt)
        {
            selectorArt = art;
            ((Image)selector.targetGraphic).sprite = ArtSprite(art);
        }

        // yopiq yoki o'qi yo'q qurol xira bo'lib turadi
        for (int i = 0; i < 2; i++)
        {
            var w = (PlayerProfile.Weapon)i;
            weaponButtons[i].interactable = PlayerProfile.IsOpen(w) && PlayerProfile.HasAmmo(w);
        }
    }

    private void BuildResult(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Natija ekrani", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        result = dim.gameObject;
        Vector2 center = new Vector2(0.5f, 0.5f);

        resultPanel = CreateImage(dim.rectTransform, "Oyna", Color.white);
        Place(resultPanel.rectTransform, center, Vector2.zero, new Vector2(780f, 1060f));

        resultTitle = CreateText(dim.rectTransform, "Natija", 92, TextAnchor.MiddleCenter);
        Place(resultTitle.rectTransform, center, new Vector2(0f, 290f), new Vector2(740f, 160f));
        resultTitle.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(4f, -5f);

        resultInfo = CreateText(dim.rectTransform, "Ma'lumot", 46, TextAnchor.MiddleCenter);
        Place(resultInfo.rectTransform, center, new Vector2(0f, 140f), new Vector2(680f, 70f));

        resultReward = CreateText(dim.rectTransform, "Mukofot", 52, TextAnchor.MiddleRight);
        Place(resultReward.rectTransform, center, new Vector2(-132f, 70f), new Vector2(300f, 70f));
        Image reward = CoinIcon(resultReward.rectTransform, 60f);
        reward.rectTransform.anchoredPosition = new Vector2(190f, 0f);

        nextButton = ResultButton(dim.rectTransform, "Keyingi level", "res_gold", OnNextLevel).gameObject;
        againButton = ResultButton(dim.rectTransform, "Qayta o'ynash", "res_blue", OnNewGame);
        levelsResultButton = ResultButton(dim.rectTransform, "Levellar", "res_blue", ShowLevels);

        // salyut eng oxirida qo'shiladi, shunda oyna ustida ko'rinadi
        RectTransform sky = CreateRect(dim.rectTransform, "Salyut");
        Stretch(sky, Vector2.zero, Vector2.one);
        sky.gameObject.AddComponent<Fireworks>();
        fireworks = sky.gameObject;
        fireworks.SetActive(false);
    }

    private Button ResultButton(RectTransform parent, string label, string art, UnityEngine.Events.UnityAction onClick)
    {
        Button button = CreateButton(parent, label + " tugmasi", label, Color.white, 52, onClick);
        Image image = (Image)button.targetGraphic;
        image.sprite = ArtSprite(art);
        image.type = Image.Type.Simple;
        Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580f, 130f));
        return button;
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