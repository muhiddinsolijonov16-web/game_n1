using Game.View;
using UnityEngine;
using UnityEngine.UI;

// GameUI'ning online qismi: "Online o'ynash" tugmasi, raqib qidirish oynasi va uzilish.
public sealed partial class GameUI
{
    private GameObject search;
    private Text searchText;

    private void BuildOnlineButton(RectTransform area)
    {
        Button duel = CreateButton(area, "Online 2 tugmasi", "Online: 2 kishi", ButtonColor, 40, () => OnOnline(2));
        Place((RectTransform)duel.transform, new Vector2(0.5f, 0f), new Vector2(-235f, 610f), new Vector2(450f, 100f));
        Button four = CreateButton(area, "Online 4 tugmasi", "Online: 4 kishi", ButtonColor, 40, () => OnOnline(4));
        Place((RectTransform)four.transform, new Vector2(0.5f, 0f), new Vector2(235f, 610f), new Vector2(450f, 100f));
        BuildInviteButton(area);
    }

    private void BuildSearch(RectTransform canvas)
    {
        Image dim = CreateImage(canvas, "Raqib qidirish", DimColor);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform, Vector2.zero, Vector2.one);
        search = dim.gameObject;

        Vector2 center = new Vector2(0.5f, 0.5f);
        searchText = CreateText(dim.rectTransform, "Yozuv", 52, TextAnchor.MiddleCenter);
        Place(searchText.rectTransform, center, new Vector2(0f, 120f), new Vector2(900f, 200f));

        Button back = CreateButton(dim.rectTransform, "Bekor", "Bekor qilish", SecondButtonColor, 44, ShowMenu);
        Place((RectTransform)back.transform, center, new Vector2(0f, -120f), new Vector2(440f, 110f));
        search.SetActive(false);
    }

    private void OnOnline(int players)
    {
        StartOnline(0, players);
    }

    // friendId = 0 bo'lsa tasodifiy raqib
    private void StartOnline(long friendId, int players = 2)
    {
        waitingFriend = friendId > 0;
        session.SearchOnline(friendId, players);
        matchStarted = false;
        session.Paused = true;
        menu.SetActive(false);
        result.SetActive(false);
        hud.SetActive(false);
        search.SetActive(true);
    }

    private void OnlineFailedScreen(string reason)
    {
        menu.SetActive(false);
        search.SetActive(true);
        searchText.text = reason;
    }

    private void UpdateOnline()
    {
        PollFriends();

        if (search.activeSelf)
        {
            if (session.Online == GameSession.OnlineState.Searching)
            {
                searchText.text = (waitingFriend ? "Do'stingiz kutilmoqda" : session.OnlineSize == 4 ? "3 ta raqib kutilmoqda" : "Raqib qidirilmoqda") + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3)
                    + "\n" + session.SearchSeconds + " soniya";
            }
            else if (session.Online == GameSession.OnlineState.Playing)
            {
                search.SetActive(false);
                ShowGame();
            }
            else if (session.Online == GameSession.OnlineState.Failed)
            {
                searchText.text = session.OnlineError;
            }
        }
        else if (session.Online == GameSession.OnlineState.Failed)
        {
            // o'yin paytida uzildi: menyuga qaytamiz
            string reason = session.OnlineError; // ShowMenu online holatini tozalaydi
            ShowMenu();
            OnlineFailedScreen(reason);
        }
    }
}
