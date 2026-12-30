using System.Collections.Generic;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// GameUI'ning do'stlar qismi: ID orqali qo'shish, so'rovni qabul qilish va o'yinga chaqirish.
public sealed partial class GameUI
{
    private const int FriendRows = 7;
    private const float FriendPollSeconds = 5f;

    private GameObject friendsPanel;
    private InputField friendInput;
    private Text friendsNote;
    private readonly GameObject[] friendRows = new GameObject[FriendRows];
    private readonly Text[] friendNames = new Text[FriendRows];
    private readonly Button[] friendActions = new Button[FriendRows];
    private readonly Button[] friendRemoves = new Button[FriendRows];
    private readonly List<string[]> friendList = new List<string[]>(); // tur, id, ism, reyting
    private Button friendNext;
    private int friendPage;
    private Button inviteButton;
    private long inviterId;
    private float nextFriendPoll;
    private bool pollingFriends;
    private bool waitingFriend;

    // Asosiy menyudagi "sizni chaqiryapti" tugmasi, chaqiruv bo'lsagina ko'rinadi
    private void BuildInviteButton(RectTransform root)
    {
        inviteButton = UIKit.TextButton(root, "btn_green", "", 40, () =>
        {
            inviteButton.gameObject.SetActive(false);
            StartOnline(inviterId);
        });
        UIKit.Place((RectTransform)inviteButton.transform, new Vector2(0.5f, 0f), 0f, 790f, 900f, 120f);
        inviteButton.gameObject.SetActive(false);
    }

    private void BuildFriends()
    {
        RectTransform w = Overlay("Do'stlar oynasi", L.T("DO'STLAR"), out friendsPanel);

        Image box = UIKit.Panel(w, "slot");
        box.raycastTarget = true;
        UIKit.Top(box.rectTransform, -190f, 270f, 560f, 104f);
        Text typed = UIKit.Label(box.transform, "", 46);
        UIKit.Stretch(typed.rectTransform);
        Text hint = UIKit.Label(box.transform, L.T("Do'stingiz ID si"), 38);
        hint.color = new Color(1f, 1f, 1f, 0.45f);
        UIKit.Stretch(hint.rectTransform);
        friendInput = box.gameObject.AddComponent<InputField>();
        friendInput.textComponent = typed;
        friendInput.placeholder = hint;
        friendInput.contentType = InputField.ContentType.IntegerNumber;
        friendInput.characterLimit = 12;

        Button add = UIKit.TextButton(w, "btn_blue", L.T("Qo'shish"), 40, OnAddFriend);
        UIKit.Top((RectTransform)add.transform, 290f, 270f, 340f, 104f);

        friendsNote = UIKit.Fit(UIKit.Label(w, "", 36));
        friendsNote.color = UIKit.Gold;
        UIKit.Top(friendsNote.rectTransform, 0f, 370f, 960f, 70f);

        for (int i = 0; i < FriendRows; i++)
        {
            int row = i;
            Image line = UIKit.Panel(w, "row");
            UIKit.Top(line.rectTransform, 0f, 480f + i * 134f, 980f, 126f);
            friendRows[i] = line.gameObject;

            friendNames[i] = UIKit.Fit(UIKit.Label(line.transform, "", 36, TextAnchor.MiddleLeft));
            friendNames[i].supportRichText = false;
            UIKit.Top(friendNames[i].rectTransform, -220f, 63f, 480f, 100f);

            friendActions[i] = UIKit.TextButton(line.transform, "btn_blue", "", 34, () => OnFriendAction(row));
            UIKit.Top((RectTransform)friendActions[i].transform, 210f, 63f, 340f, 96f);

            friendRemoves[i] = UIKit.TextButton(line.transform, "btn_red", "X", 40, () => OnFriendRemove(row));
            UIKit.Top((RectTransform)friendRemoves[i].transform, 428f, 63f, 96f, 96f);
        }

        friendNext = UIKit.TextButton(w, "btn_dark", L.T("Keyingi sahifa"), 38, () =>
        {
            friendPage++;
            ShowFriends();
        });
        UIKit.Top((RectTransform)friendNext.transform, 0f, 1430f, 460f, 96f);

        Button back = UIKit.TextButton(w, "btn_dark", L.T("Orqaga"), 44, () => friendsPanel.SetActive(false));
        UIKit.Top((RectTransform)back.transform, 0f, 1570f, 520f, 120f);
        friendsPanel.SetActive(false);
    }

    // Profil ustida ochiladigan to'liq oyna
    private RectTransform Overlay(string name, string title, out GameObject screen)
    {
        Image dim = UIKit.Box(safeRoot, name, new Color(0.03f, 0.06f, 0.14f, 0.98f));
        dim.raycastTarget = true;
        UIKit.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
        screen = dim.gameObject;

        RectTransform window = UIKit.Node(dim.transform, "Oyna");
        UIKit.Place(window, new Vector2(0.5f, 0.5f), 0f, 0f, 1040f, 1660f);
        UIKit.Title(window, title, 100f, 640f);
        return window;
    }

    private void OnFriends()
    {
        friendsPanel.SetActive(true);
        friendsPanel.transform.SetAsLastSibling();
        friendPage = 0;
        friendList.Clear();
        ShowFriends();
        friendsNote.text = L.T("Yuklanmoqda...");
        nextFriendPoll = 0f; // keyingi kadrda yuklanadi
    }

    // Menyu yoki do'stlar oynasi ochiq bo'lsa, har 5 soniyada ro'yxatni yangilaydi
    private async void PollFriends()
    {
        bool watching = friendsPanel.activeSelf || menu.activeSelf;
        if (!watching || pollingFriends || Time.unscaledTime < nextFriendPoll) return;

        pollingFriends = true;
        string table = await ProfileApi.Friends(GameSession.ServerUrl, GameSession.Token);
        if (this == null) return;

        pollingFriends = false;
        nextFriendPoll = Time.unscaledTime + FriendPollSeconds;
        if (table == null)
        {
            inviteButton.gameObject.SetActive(false);
            friendsNote.text = L.T("Serverga ulanib bo'lmadi");
            return;
        }

        friendList.Clear();
        foreach (string line in table.Split('\n'))
        {
            string[] cells = line.Split('\t');
            if (cells.Length == 4) friendList.Add(cells);
        }

        if (friendsNote.text == L.T("Yuklanmoqda...") || friendsNote.text == L.T("Serverga ulanib bo'lmadi"))
            friendsNote.text = friendList.Count == 0 ? L.T("Hali do'stingiz yo'q") : string.Empty;
        ShowFriends();

        string[] invite = friendList.Find(f => f[0] == "i");
        inviteButton.gameObject.SetActive(invite != null);
        if (invite == null) return;
        inviterId = long.Parse(invite[1]);
        inviteButton.GetComponentInChildren<Text>(true).text = L.F("{0} chaqiryapti: o'ynash", invite[2]);
    }

    private void ShowFriends()
    {
        if (friendPage * FriendRows >= friendList.Count) friendPage = 0;
        for (int i = 0; i < FriendRows; i++)
        {
            int index = friendPage * FriendRows + i;
            bool used = index < friendList.Count;
            friendRows[i].SetActive(used);
            if (!used) continue;

            string[] friend = friendList[index];
            friendNames[i].text = friend[2] + "  (" + friend[3] + ")";
            friendActions[i].GetComponentInChildren<Text>(true).text =
                L.T(friend[0] == "i" ? "O'YNASH" : friend[0] == "r" ? "Qabul qilish" : "Chaqirish");
        }
        friendNext.gameObject.SetActive(friendList.Count > FriendRows);
    }

    private void OnFriendAction(int row)
    {
        int index = friendPage * FriendRows + row;
        if (index >= friendList.Count) return;

        long id = long.Parse(friendList[index][1]);
        if (friendList[index][0] == "r")
        {
            ChangeFriend("add", id, "Do'st qo'shildi");
            return;
        }

        friendsPanel.SetActive(false);
                inviteButton.gameObject.SetActive(false);
        StartOnline(id);
    }

    private void OnFriendRemove(int row)
    {
        int index = friendPage * FriendRows + row;
        if (index < friendList.Count) ChangeFriend("remove", long.Parse(friendList[index][1]), "O'chirildi");
    }

    private void OnAddFriend()
    {
        long id;
        if (!long.TryParse(friendInput.text, out id) || id <= 0)
        {
            friendsNote.text = L.T("ID raqamini yozing");
            return;
        }
        ChangeFriend("add", id, "So'rov yuborildi");
    }

    private async void ChangeFriend(string action, long id, string success)
    {
        friendsNote.text = L.T("Kutilmoqda...");
        int status = await ProfileApi.ChangeFriend(GameSession.ServerUrl, GameSession.Token, action, id);
        if (this == null) return;

        friendsNote.text = L.T(status == 200 ? success
            : status == 404 ? "Bunday ID topilmadi"
            : status == 400 ? "O'zingizni qo'sha olmaysiz"
            : "Serverga ulanib bo'lmadi");
        if (status == 200) friendInput.text = string.Empty;
        nextFriendPoll = 0f;
    }
}
