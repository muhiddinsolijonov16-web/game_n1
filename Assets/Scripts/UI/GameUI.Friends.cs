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
    private void BuildInviteButton(RectTransform area)
    {
        inviteButton = CreateButton(area, "Chaqiruv tugmasi", "Chaqiruv", ButtonColor, 40, () =>
        {
            inviteButton.gameObject.SetActive(false);
            StartOnline(inviterId);
        });
        Place((RectTransform)inviteButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 850f), new Vector2(900f, 110f));
        inviteButton.gameObject.SetActive(false);
    }

    private void BuildFriends(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Do'stlar oynasi", new Color(0.04f, 0.08f, 0.18f, 0.98f));
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        friendsPanel = dim.gameObject;

        Vector2 center = new Vector2(0.5f, 0.5f);
        Text title = CreateText(dim.rectTransform, "Sarlavha", 64, TextAnchor.MiddleCenter);
        title.text = "DO'STLAR";
        Place(title.rectTransform, center, new Vector2(0f, 800f), new Vector2(900f, 110f));

        Image box = CreateImage(dim.rectTransform, "ID maydoni", SecondButtonColor);
        box.raycastTarget = true;
        Place(box.rectTransform, center, new Vector2(-190f, 660f), new Vector2(520f, 100f));
        Text typed = CreateText(box.rectTransform, "ID", 46, TextAnchor.MiddleCenter);
        Stretch(typed.rectTransform, Vector2.zero, Vector2.one);
        Text hint = CreateText(box.rectTransform, "Izoh", 40, TextAnchor.MiddleCenter);
        hint.text = "Do'stingiz ID si";
        hint.color = new Color(1f, 1f, 1f, 0.45f);
        Stretch(hint.rectTransform, Vector2.zero, Vector2.one);
        friendInput = box.gameObject.AddComponent<InputField>();
        friendInput.textComponent = typed;
        friendInput.placeholder = hint;
        friendInput.contentType = InputField.ContentType.IntegerNumber;
        friendInput.characterLimit = 12;

        Button add = CreateButton(dim.rectTransform, "Qo'shish", "Qo'shish", ButtonColor, 42, OnAddFriend);
        Place((RectTransform)add.transform, center, new Vector2(270f, 660f), new Vector2(320f, 100f));

        friendsNote = CreateText(dim.rectTransform, "Xabar", 36, TextAnchor.MiddleCenter);
        Place(friendsNote.rectTransform, center, new Vector2(0f, 560f), new Vector2(960f, 70f));

        for (int i = 0; i < FriendRows; i++)
        {
            int row = i;
            RectTransform line = CreateRect(dim.rectTransform, "Qator " + i);
            Place(line, center, new Vector2(0f, 450f - i * 130f), new Vector2(980f, 115f));
            friendRows[i] = line.gameObject;

            friendNames[i] = CreateText(line, "Ism", 36, TextAnchor.MiddleLeft);
            friendNames[i].supportRichText = false;
            Place(friendNames[i].rectTransform, center, new Vector2(-240f, 0f), new Vector2(480f, 110f));

            friendActions[i] = CreateButton(line, "Amal", "Chaqirish", ButtonColor, 36, () => OnFriendAction(row));
            Place((RectTransform)friendActions[i].transform, center, new Vector2(180f, 0f), new Vector2(330f, 95f));

            friendRemoves[i] = CreateButton(line, "O'chirish", "X", SecondButtonColor, 40, () => OnFriendRemove(row));
            Place((RectTransform)friendRemoves[i].transform, center, new Vector2(430f, 0f), new Vector2(110f, 95f));
        }

        friendNext = CreateButton(dim.rectTransform, "Keyingi", "Keyingi sahifa", SecondButtonColor, 38, () =>
        {
            friendPage++;
            ShowFriends();
        });
        Place((RectTransform)friendNext.transform, center, new Vector2(0f, -500f), new Vector2(420f, 90f));

        Button back = CreateButton(dim.rectTransform, "Orqaga", "Orqaga", SecondButtonColor, 44, () => friendsPanel.SetActive(false));
        Place((RectTransform)back.transform, center, new Vector2(0f, -720f), new Vector2(520f, 110f));
        friendsPanel.SetActive(false);
    }

    private void OnFriends()
    {
        friendsPanel.SetActive(true);
        friendsPanel.transform.SetAsLastSibling();
        friendPage = 0;
        friendList.Clear();
        ShowFriends();
        friendsNote.text = "Yuklanmoqda...";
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
            friendsNote.text = "Serverga ulanib bo'lmadi";
            return;
        }

        friendList.Clear();
        foreach (string line in table.Split('\n'))
        {
            string[] cells = line.Split('\t');
            if (cells.Length == 4) friendList.Add(cells);
        }

        if (friendsNote.text == "Yuklanmoqda..." || friendsNote.text == "Serverga ulanib bo'lmadi")
            friendsNote.text = friendList.Count == 0 ? "Hali do'stingiz yo'q" : string.Empty;
        ShowFriends();

        string[] invite = friendList.Find(f => f[0] == "i");
        inviteButton.gameObject.SetActive(invite != null);
        if (invite == null) return;
        inviterId = long.Parse(invite[1]);
        inviteButton.GetComponentInChildren<Text>(true).text = invite[2] + " chaqiryapti: o'ynash";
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
                friend[0] == "i" ? "O'ynash" : friend[0] == "r" ? "Qabul qilish" : "Chaqirish";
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
        accountPanel.SetActive(false);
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
            friendsNote.text = "ID raqamini yozing";
            return;
        }
        ChangeFriend("add", id, "So'rov yuborildi");
    }

    private async void ChangeFriend(string action, long id, string success)
    {
        friendsNote.text = "Kutilmoqda...";
        int status = await ProfileApi.ChangeFriend(GameSession.ServerUrl, GameSession.Token, action, id);
        if (this == null) return;

        friendsNote.text = status == 200 ? success
            : status == 404 ? "Bunday ID topilmadi"
            : status == 400 ? "O'zingizni qo'sha olmaysiz"
            : "Serverga ulanib bo'lmadi";
        if (status == 200) friendInput.text = string.Empty;
        nextFriendPoll = 0f;
    }
}
