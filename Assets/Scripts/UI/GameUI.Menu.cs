using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Bosh menyu: O'ynash, kunlik vazifa, laboratoriya, qal'alar va do'kon.
public sealed partial class GameUI
{
    private GameObject menu;
    private Text playText;
    private Text menuLevel;
    private GameObject otherButton;
    private Image dailyBar;
    private Text dailyCount;

    private void BuildMenu()
    {
        RectTransform root = Screen_("Bosh menyu", out menu);
        var bottom = new Vector2(0.5f, 0f);

        Button play = UIKit.TextButton(root, "btn_gold", L.T("O'YNASH"), 100, OnPlay);
        UIKit.Place((RectTransform)play.transform, bottom, 0f, 500f, 800f, 190f);
        playText = UIKit.TextOf(play);
        UIKit.Stretch(playText.rectTransform, 50f, 14f, 130f, 14f);
        Text arrows = UIKit.Label(play.transform, "»", 110);
        arrows.color = UIKit.Ink;
        UIKit.Place(arrows.rectTransform, new Vector2(1f, 0.5f), -90f, 8f, 110f, 150f);

        // o'yin to'xtatilgan bo'lsa, boshqa rejim tanlash
        Button other = UIKit.TextButton(root, "btn_dark", L.T("Boshqa o'yin"), 38, () => Open(modes));
        UIKit.Place((RectTransform)other.transform, bottom, 0f, 660f, 460f, 90f);
        otherButton = other.gameObject;

        menuLevel = UIKit.Fit(UIKit.Label(root, "", 64));
        menuLevel.color = UIKit.Gold;
        UIKit.Place(menuLevel.rectTransform, bottom, 0f, 760f, 700f, 90f);

        Image daily = UIKit.Panel(root, "row");
        UIKit.Place(daily.rectTransform, bottom, 0f, 305f, 880f, 150f);
        UIKit.Clickable(daily, ShowQuests);
        UIKit.Icon(daily.transform, "ic_badge", -360f, 75f, 100f);
        Text title = UIKit.Fit(UIKit.Label(daily.transform, L.T("KUNLIK VAZIFA"), 40, TextAnchor.MiddleLeft));
        UIKit.Top(title.rectTransform, -40f, 48f, 500f, 52f);
        RectTransform bar = UIKit.Node(daily.transform, "Jarayon");
        UIKit.Top(bar, -50f, 102f, 480f, 34f);
        dailyBar = UIKit.Bar(bar, UIKit.Gold);
        dailyCount = UIKit.Label(daily.transform, "0 / 4", 38);
        UIKit.Top(dailyCount.rectTransform, 252f, 102f, 120f, 50f);
        UIKit.Icon(daily.transform, "ic_gift", 362f, 75f, 100f);

        MenuTile(root, "LABORATORIYA", "ic_flask", -304f, ShowLab);
        RectTransform castleTile = MenuTile(root, "QAL'ALAR", null, 0f, ShowCastles);
        castleIcon = CastlePicture(castleTile, 0f, 64f, 92f, 100f);
        MenuTile(root, "DO'KON", "ic_cart", 304f, ShowShop);

        BuildInviteButton(root);
    }

    private RawImage castleIcon; // tanlangan qal'a rasmi

    private RectTransform MenuTile(RectTransform root, string label, string icon, float x, UnityEngine.Events.UnityAction click)
    {
        Image tile = UIKit.Panel(root, "btn_dark");
        UIKit.Place(tile.rectTransform, new Vector2(0.5f, 0f), x, 120f, 292f, 180f);
        UIKit.Clickable(tile, click);
        if (icon != null) UIKit.Icon(tile.transform, icon, 0f, 64f, 90f);
        Text text = UIKit.Fit(UIKit.Label(tile.transform, L.T(label), 36));
        UIKit.Top(text.rectTransform, 0f, 142f, 270f, 56f);
        return tile.rectTransform;
    }

    private void ShowMenu()
    {
        // online o'yindan menyuga chiqish = o'yinni tark etish
        if (session.Online != GameSession.OnlineState.Off)
        {
            session.LeaveOnline();
            matchStarted = false;
        }

        Open(menu);
        RefreshMenu();
        SyncEconomy();
    }

    private void RefreshMenu()
    {
        bool canContinue = matchStarted && !session.IsOver;
        castleIcon.texture = SkinTexture(PlayerProfile.Skin);
        playText.text = L.T(canContinue ? "DAVOM ETISH" : "O'YNASH");
        otherButton.SetActive(canContinue);
        menuLevel.text = L.F("Level {0}", canContinue ? session.Level : LevelProgress.Unlocked);

        int done = 0;
        for (int i = 0; i < Economy.QuestCount; i++)
            if (PlayerStats.QuestDone(i)) done++;
        dailyCount.text = done + " / " + Economy.QuestCount;
        UIKit.SetBar(dailyBar, done / (float)Economy.QuestCount);
    }

    private void OnPlay()
    {
        // tugallanmagan o'yin davom etadi, aks holda rejim tanlanadi
        if (matchStarted && !session.IsOver) ShowGame();
        else Open(modes);
    }
}
