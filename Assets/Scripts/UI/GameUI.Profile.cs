using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Profil: avatar, ism (username), daraja, statistika, ulashish.
public sealed partial class GameUI
{
    private GameObject profile;
    private Image profileAvatar;
    private InputField nameInput;
    private Text rankText;
    private Text rankNumber;
    private Text xpText;
    private Image xpBar;
    private readonly Text[] statValues = new Text[4];
    private readonly Text[] statRows = new Text[3];
    private Text idText;
    private Text profileNote;
    private float resetUntil;
    private bool savingName;

    private void BuildProfile()
    {
        RectTransform w = Window("Profil", L.T("PROFIL"), 1640f, out profile, ShowMenu);

        // avatar
        Image frame = UIKit.Panel(w, "row");
        UIKit.Top(frame.rectTransform, -300f, 330f, 330f, 330f);
        UIKit.Clickable(frame, NextAvatar);
        profileAvatar = UIKit.Icon(frame.transform, "avatar0", 0f, 165f, 300f);
        Image pencil = UIKit.Panel(frame.transform, "btn_dark");
        UIKit.Top(pencil.rectTransform, 122f, 44f, 80f, 80f);
        UIKit.Icon(pencil.transform, "ic_pencil", 0f, 40f, 44f);

        // ism
        Image nameBox = UIKit.Panel(w, "row");
        UIKit.Top(nameBox.rectTransform, 170f, 242f, 570f, 154f);
        Text caption = UIKit.Label(nameBox.transform, L.T("Ism"), 32, TextAnchor.MiddleLeft);
        caption.color = UIKit.Soft;
        UIKit.Top(caption.rectTransform, -50f, 40f, 420f, 40f);

        Image field = UIKit.Box(nameBox.transform, "Ism maydoni", Color.clear);
        field.raycastTarget = true;
        UIKit.Top(field.rectTransform, -50f, 100f, 420f, 70f);
        Text typed = UIKit.Label(field.transform, "", 50, TextAnchor.MiddleLeft);
        typed.supportRichText = false;
        UIKit.Stretch(typed.rectTransform);
        nameInput = field.gameObject.AddComponent<InputField>();
        nameInput.textComponent = typed;
        nameInput.characterLimit = 16;
        nameInput.onEndEdit.AddListener(OnNameEntered);

        Image edit = UIKit.Panel(nameBox.transform, "btn_dark");
        UIKit.Top(edit.rectTransform, 225f, 77f, 90f, 90f);
        UIKit.Clickable(edit, () => nameInput.ActivateInputField());
        UIKit.Icon(edit.transform, "ic_pencil", 0f, 45f, 48f);

        // daraja
        Image rank = UIKit.Panel(w, "row");
        UIKit.Top(rank.rectTransform, 170f, 414f, 570f, 164f);
        Image badge = UIKit.Box(rank.transform, "Nishon", Color.white);
        badge.sprite = UIKit.Art("plate_open");
        UIKit.Top(badge.rectTransform, -212f, 82f, 106f, 120f);
        rankNumber = UIKit.Label(badge.transform, "1", 56);
        UIKit.Stretch(rankNumber.rectTransform);
        rankText = UIKit.Fit(UIKit.Label(rank.transform, "", 40, TextAnchor.MiddleLeft));
        rankText.color = UIKit.Gold;
        UIKit.Top(rankText.rectTransform, 66f, 48f, 400f, 52f);
        RectTransform xp = UIKit.Node(rank.transform, "XP");
        UIKit.Top(xp, 24f, 112f, 316f, 34f);
        xpBar = UIKit.Bar(xp, UIKit.Gold);
        xpText = UIKit.Fit(UIKit.Label(rank.transform, "", 28));
        UIKit.Top(xpText.rectTransform, 232f, 112f, 100f, 60f);

        // 4 ta kartochka
        string[] icons = { "ic_swords", "ic_cup", "star_on", "ic_badge" };
        string[] names = { "O'yinlar", "G'alabalar", "Yulduzlar", "Reyting" };
        for (int i = 0; i < 4; i++)
        {
            Image card = UIKit.Panel(w, "row");
            UIKit.Top(card.rectTransform, (i - 1.5f) * 232f, 620f, 222f, 200f);
            UIKit.Icon(card.transform, icons[i], 0f, 52f, 68f);
            Text name = UIKit.Fit(UIKit.Label(card.transform, L.T(names[i]), 32));
            name.color = UIKit.Soft;
            UIKit.Top(name.rectTransform, 0f, 118f, 206f, 44f);
            statValues[i] = UIKit.Fit(UIKit.Label(card.transform, "0", 46));
            UIKit.Top(statValues[i].rectTransform, 0f, 166f, 206f, 56f);
        }

        // statistika
        Image stats = UIKit.Panel(w, "row");
        UIKit.Top(stats.rectTransform, 0f, 900f, 920f, 330f);
        Text header = UIKit.Label(stats.transform, L.T("Statistika"), 42, TextAnchor.MiddleLeft);
        header.color = UIKit.Gold;
        UIKit.Top(header.rectTransform, 0f, 50f, 840f, 56f);
        string[] rowIcons = { "ic_target", "ic_clock", "ic_four" };
        string[] rowNames = { "Eng yuqori level:", "Umumiy o'yin vaqti:", "Yuborilgan askarlar:" };
        for (int i = 0; i < 3; i++)
        {
            float y = 126f + i * 72f;
            UIKit.Icon(stats.transform, rowIcons[i], -398f, y, 50f);
            Text name = UIKit.Fit(UIKit.Label(stats.transform, L.T(rowNames[i]), 36, TextAnchor.MiddleLeft));
            name.color = UIKit.Soft;
            UIKit.Top(name.rectTransform, -80f, y, 560f, 52f);
            statRows[i] = UIKit.Label(stats.transform, "", 38, TextAnchor.MiddleRight);
            UIKit.Top(statRows[i].rectTransform, 300f, y, 240f, 52f);
            Image line = UIKit.Box(stats.transform, "Chiziq", new Color(1f, 1f, 1f, 0.08f));
            UIKit.Top(line.rectTransform, 0f, y + 36f, 850f, 2f);
        }

        // ID: do'st qo'shish uchun kerak
        idText = UIKit.Label(w, "", 36, TextAnchor.MiddleLeft);
        UIKit.Top(idText.rectTransform, -200f, 1112f, 500f, 60f);
        Button copy = UIKit.TextButton(w, "btn_dark", L.T("ID nusxalash"), 32, CopyId);
        UIKit.Top((RectTransform)copy.transform, 270f, 1112f, 370f, 84f);

        Button friends = UIKit.TextButton(w, "btn_dark", L.T("Do'stlar"), 40, OnFriends);
        UIKit.Top((RectTransform)friends.transform, -235f, 1230f, 450f, 110f);
        Button leaders = UIKit.TextButton(w, "btn_dark", L.T("Liderlar"), 40, OnLeaders);
        UIKit.Top((RectTransform)leaders.transform, 235f, 1230f, 450f, 110f);

        Button share = UIKit.TextButton(w, "btn_blue", L.T("Ulashish"), 40, OnShare);
        UIKit.Top((RectTransform)share.transform, -235f, 1362f, 450f, 120f);
        UIKit.Icon(share.transform, "ic_share", -160f, 60f, 56f);
        UIKit.Stretch(UIKit.TextOf(share).rectTransform, 100f, 8f, 24f, 8f);
        Button reset = UIKit.TextButton(w, "btn_gold", L.T("Statistikani tozalash"), 36, OnResetStats);
        UIKit.Top((RectTransform)reset.transform, 235f, 1362f, 450f, 120f);

        profileNote = UIKit.Fit(UIKit.Label(w, "", 34));
        profileNote.color = UIKit.Gold;
        UIKit.Top(profileNote.rectTransform, 0f, 1490f, 920f, 90f);
    }

    private void ShowProfile()
    {
        Open(profile);
        resetUntil = 0f;
        profileNote.text = string.Empty;
        RefreshProfile();
        SyncEconomy();
    }

    private void RefreshProfile()
    {
        var server = PlayerProfile.Server;
        profileAvatar.sprite = UIKit.Art("avatar" + PlayerStats.Avatar);
        if (!nameInput.isFocused) nameInput.SetTextWithoutNotify(PlayerProfile.DisplayName);

        PlayerStats.LevelInfo(out int level, out int current, out int need);
        rankNumber.text = level.ToString();
        rankText.text = L.T("Daraja") + ": " + L.T(PlayerStats.RankName);
        UIKit.SetBar(xpBar, current / (float)need);
        xpText.text = current + " / " + need + "\nXP";

        statValues[0].text = PlayerStats.Games.ToString();
        statValues[1].text = PlayerStats.Wins.ToString();
        statValues[2].text = LevelProgress.TotalStars.ToString();
        statValues[3].text = server.Id > 0 ? server.Rating.ToString() : "—";

        int best = LevelProgress.BestLevel;
        statRows[0].text = best + " / " + LevelCatalog.LevelCount;
        int minutes = PlayerStats.Seconds / 60;
        statRows[1].text = L.F("{0} soat {1} daq", minutes / 60, minutes % 60);
        statRows[2].text = Number(PlayerStats.SoldiersSent);

        idText.text = L.F("Sizning ID: {0}", server.Id > 0 ? server.Id.ToString() : "—");
    }

    private void NextAvatar()
    {
        PlayerStats.Avatar = PlayerStats.Avatar + 1;
        RefreshProfile();
        RefreshTopBar();
    }

    private async void OnNameEntered(string value)
    {
        string name = value.Trim();
        if (savingName || name == PlayerProfile.DisplayName) return;

        savingName = true;
        profileNote.text = L.T("Kutilmoqda...");
        string error = await PlayerProfile.Rename(name);
        if (this == null) return;

        savingName = false;
        profileNote.text = L.T(error ?? "Saqlandi");
        nameInput.SetTextWithoutNotify(PlayerProfile.DisplayName);
        RefreshTopBar();
    }

    private void CopyId()
    {
        long id = PlayerProfile.Server.Id;
        if (id <= 0)
        {
            profileNote.text = L.T("Serverga ulanib bo'lmadi");
            return;
        }
        GUIUtility.systemCopyBuffer = id.ToString();
        profileNote.text = L.T("Nusxalandi");
    }

    private void OnShare()
    {
        long id = PlayerProfile.Server.Id;
        string text = L.F("Men Ordenix o'ynayapman! Ismim: {0}, yulduzlar: {1}/60. Meni do'st qilib qo'shing, ID: {2}",
            PlayerProfile.DisplayName, LevelProgress.TotalStars, id > 0 ? id.ToString() : "—");
        if (PlayerStats.Share(text)) profileNote.text = L.T("Nusxalandi");
    }

    // ikki marta bosish kerak: tasodifan o'chib ketmasin
    private void OnResetStats()
    {
        if (Time.unscaledTime > resetUntil)
        {
            resetUntil = Time.unscaledTime + 5f;
            profileNote.text = L.T("Tasdiqlash uchun yana bosing");
            return;
        }
        resetUntil = 0f;
        PlayerStats.ResetStatistics();
        RefreshProfile();
        profileNote.text = L.T("Statistika tozalandi");
    }
}
