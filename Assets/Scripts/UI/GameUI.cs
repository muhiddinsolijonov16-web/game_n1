using System;
using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// O'yin interfeysining asosi: canvas, ekranlarni almashtirish, tepa panel va statistika.
/// Har bir ekran alohida faylda (GameUI.*.cs). GameSession bilan bir obyektda turadi.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(GameSession))]
public sealed partial class GameUI : MonoBehaviour
{
    private const float TopBarHeight = 180f;

    private GameSession session;
    private GameObject canvasObject;
    private RectTransform safeRoot;
    private RectTransform screenRoot; // tepa panel ostidagi joy
    private GameObject backdrop;
    private GameObject topBar;
    private GameObject[] screens;

    private bool matchStarted;
    private int recordedMatch;
    private Rect appliedSafeArea;

    private void Awake()
    {
        session = GetComponent<GameSession>();
        session.UseExternalHud();
        session.Paused = true;
        Application.targetFrameRate = 60;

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
        UpdateQuests();
        HandleBackKey();

        if (!session.HasMatch) return;

        if (hud.activeSelf) UpdateHud();

        bool fighting = hud.activeSelf && !session.IsOver && !session.Paused;
        if (fighting) PlayerStats.AddPlayTime(Mathf.Min(0.25f, Time.unscaledDeltaTime));

        if (session.IsOver && hud.activeSelf && !result.activeSelf)
        {
            RecordMatch();
            ShowResult();
        }
    }

    // O'yin tugaganda statistika va yulduzlar bir marta yoziladi
    private void RecordMatch()
    {
        if (recordedMatch == session.MatchNumber) return;
        recordedMatch = session.MatchNumber;

        bool won = session.HumanWon;
        PlayerStats.RecordMatch(won, session.IsOnlineMatch, session.SoldiersSent);

        earnedStars = 0;
        if (won && !session.IsOnlineMatch)
        {
            // 1 - g'alaba, 2 - xaritaning 60% i, 3 - kamida 60 soniya qolgan
            earnedStars = 1;
            if (session.ControlPercent(session.HumanPlayerId) >= 60) earnedStars++;
            if (session.SecondsLeft >= 60f) earnedStars++;
            LevelProgress.SetStars(session.Level, earnedStars);
        }
    }

    // ------------------------------------------------------------ ekranlar

    // Bitta ekranni ko'rsatadi, qolganlarini yopadi
    private void Show(GameObject screen)
    {
        foreach (GameObject other in screens) other.SetActive(other == screen);
        bool inMenus = screen != hud && screen != result && screen != search;
        topBar.SetActive(inMenus);
        backdrop.SetActive(screen != hud && screen != result);
        if (inMenus) RefreshTopBar();
    }

    // Menyu bo'limini ochadi (o'yin to'xtab turadi)
    private void Open(GameObject screen)
    {
        session.Paused = true;
        GameAudio.MenuMusic();
        Show(screen);
    }

    private void ShowGame()
    {
        selectorMenu.SetActive(false);
        matchStarted = true;
        Show(hud);
        session.Paused = false;
        GameAudio.BattleMusic();
    }

    private void HandleBackKey()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (leadersPanel.activeSelf) leadersPanel.SetActive(false);
        else if (friendsPanel.activeSelf) friendsPanel.SetActive(false);
        else if (menu.activeSelf) Application.Quit();
        else if (levels.activeSelf) Open(modes);
        else ShowMenu();
#endif
    }

    // ------------------------------------------------------------ qurish

    private void BuildCanvas()
    {
        canvasObject = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        BuildBackdrop(canvasObject.transform);

        safeRoot = UIKit.Node(canvasObject.transform, "Xavfsiz maydon");
        UIKit.Stretch(safeRoot);
        appliedSafeArea = new Rect();
        ApplySafeArea();

        screenRoot = UIKit.Node(safeRoot, "Ekranlar");
        UIKit.Stretch(screenRoot, 0f, 0f, 0f, TopBarHeight);

        BuildHud();
        BuildMenu();
        BuildModes();
        BuildLevels();
        BuildProfile();
        BuildSettings();
        BuildQuests();
        BuildShop();
        BuildCastles();
        BuildLab();
        BuildSearch();
        BuildResult();
        BuildTopBar();
        BuildLeaders();
        BuildFriends();

        screens = new[] { hud, menu, modes, levels, profile, settings, quests, shop, castles, lab, search, result };
    }

    // Hamma menyular orqasidagi fon rasmi
    private void BuildBackdrop(Transform canvas)
    {
        RectTransform root = UIKit.Node(canvas, "Fon");
        UIKit.Stretch(root);
        backdrop = root.gameObject;

        RectTransform picture = UIKit.Node(root, "Fon rasmi");
        UIKit.Stretch(picture);
        RawImage image = picture.gameObject.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>("UI/menu_bg");
        var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = 941f / 1672f;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
    }

    // Tepadagi panel: profil (ism va daraja), tanga, olmos, sozlamalar
    private Text topName;
    private Text topLevel;
    private Image topXp;
    private Image topAvatar;
    private Text topCoins;
    private Text topGems;

    private void BuildTopBar()
    {
        RectTransform bar = UIKit.Node(safeRoot, "Tepa panel");
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(0f, TopBarHeight);
        topBar = bar.gameObject;

        Image card = UIKit.Panel(bar, "row");
        UIKit.Place(card.rectTransform, new Vector2(0f, 0.5f), 190f, 0f, 350f, 130f);
        UIKit.Clickable(card, ShowProfile);
        topAvatar = UIKit.Icon(card.transform, "avatar0", -112f, 65f, 108f);
        topName = UIKit.Fit(UIKit.Label(card.transform, "", 36, TextAnchor.MiddleLeft));
        UIKit.Top(topName.rectTransform, 58f, 40f, 208f, 50f);
        topLevel = UIKit.Label(card.transform, "1", 30);
        topLevel.color = UIKit.Gold;
        UIKit.Top(topLevel.rectTransform, -30f, 92f, 56f, 40f);
        RectTransform xp = UIKit.Node(card.transform, "XP");
        UIKit.Top(xp, 82f, 92f, 156f, 28f);
        topXp = UIKit.Bar(xp, UIKit.Gold);

        topCoins = Money(bar, "coin", -12f);
        topGems = Money(bar, "ic_gem", 264f);

        Image gear = UIKit.Panel(bar, "btn_dark");
        UIKit.Place(gear.rectTransform, new Vector2(1f, 0.5f), -72f, 0f, 116f, 116f);
        UIKit.Clickable(gear, ShowSettings);
        UIKit.Icon(gear.transform, "ic_gear", 0f, 58f, 80f);
    }

    private Text Money(RectTransform bar, string icon, float x)
    {
        Image box = UIKit.Panel(bar, "slot");
        UIKit.Place(box.rectTransform, new Vector2(0.5f, 0.5f), x, 0f, 260f, 80f);
        UIKit.Clickable(box, ShowShop);

        Image picture = UIKit.Box(box.transform, "Belgi", Color.white);
        picture.sprite = UIKit.Art(icon);
        picture.preserveAspect = true;
        UIKit.Place(picture.rectTransform, new Vector2(0f, 0.5f), 24f, 0f, 84f, 84f);

        Text value = UIKit.Fit(UIKit.Label(box.transform, "0", 40));
        UIKit.Stretch(value.rectTransform, 70f, 6f, 72f, 6f);

        Image plus = UIKit.Panel(box.transform, "btn_gold");
        UIKit.Place(plus.rectTransform, new Vector2(1f, 0.5f), -28f, 0f, 76f, 76f);
        Text sign = UIKit.Label(plus.transform, "+", 56);
        sign.color = UIKit.Ink;
        UIKit.Stretch(sign.rectTransform);
        return value;
    }

    private void RefreshTopBar()
    {
        if (topName == null) return; // interfeys qurilayotganda panel hali yo'q
        PlayerStats.LevelInfo(out int level, out int current, out int need);
        topName.text = PlayerProfile.DisplayName;
        topLevel.text = level.ToString();
        UIKit.SetBar(topXp, current / (float)need);
        topAvatar.sprite = UIKit.Art("avatar" + PlayerStats.Avatar);
        topCoins.text = Number(PlayerProfile.Coins);
        topGems.text = Number(PlayerProfile.Gems);
    }

    private static string Number(int value) => value.ToString("#,0").Replace(",", " ").Replace("\u00a0", " ");

    // Modal oyna: tepada sarlavha, o'ng burchakda yopish tugmasi
    private RectTransform Window(string name, string title, float height, out GameObject screen,
        UnityEngine.Events.UnityAction close)
    {
        RectTransform root = Screen_(name, out screen);

        RectTransform holder = UIKit.Node(root, "Oyna joyi");
        UIKit.Stretch(holder, 10f, 10f, 10f, 0f);
        RectTransform window = UIKit.Node(holder, "Oyna");
        UIKit.Place(window, new Vector2(0.5f, 0.5f), 0f, 0f, 1040f, height);
        window.gameObject.AddComponent<FitScale>();

        Image panel = UIKit.Panel(window, "panel");
        panel.raycastTarget = true;
        UIKit.Stretch(panel.rectTransform, 20f, 0f, 20f, 64f);

        UIKit.Title(window, title, 68f, 640f);

        Image x = UIKit.Panel(window, "btn_dark");
        UIKit.Top(x.rectTransform, 462f, 64f, 108f, 108f);
        UIKit.Clickable(x, close);
        UIKit.Icon(x.transform, "ic_close", 0f, 54f, 50f);
        return window;
    }

    private RectTransform Screen_(string name, out GameObject screen)
    {
        RectTransform root = UIKit.Node(screenRoot, name);
        UIKit.Stretch(root);
        screen = root.gameObject;
        screen.SetActive(false);
        return root;
    }

    // ------------------------------------------------------------ yordamchilar

    /// <summary>Telefonning "o'yiq" joyi (notch) tugmalarni yopib qo'ymasligi uchun.</summary>
    private void ApplySafeArea()
    {
        Rect safe = Screen.safeArea;
        if (safe == appliedSafeArea || Screen.width <= 0 || Screen.height <= 0) return;

        appliedSafeArea = safe;
        UIKit.Anchors(safeRoot,
            new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height),
            new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height));
    }

    /// <summary>Tugmalar ishlashi uchun EventSystem. Input System o'rnatilgan bo'lsa, uning moduli olinadi.</summary>
    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        Type moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (moduleType != null)
        {
            Component module = go.AddComponent(moduleType);
            var assign = moduleType.GetMethod("AssignDefaultActions");
            if (assign != null) assign.Invoke(module, null);
            return;
        }
#endif
        go.AddComponent<StandaloneInputModule>();
    }
}
