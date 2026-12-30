using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Online qismi: raqib qidirish oynasi va uzilish.
public sealed partial class GameUI
{
    private GameObject search;
    private Text searchText;

    private void BuildSearch()
    {
        RectTransform root = Screen_("Raqib qidirish", out search);

        Image panel = UIKit.Panel(root, "panel");
        UIKit.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), 0f, 0f, 920f, 560f);
        searchText = UIKit.Fit(UIKit.Label(panel.transform, "", 52));
        UIKit.Top(searchText.rectTransform, 0f, 200f, 820f, 260f);

        Button back = UIKit.TextButton(panel.transform, "btn_dark", L.T("Bekor qilish"), 44, ShowMenu);
        UIKit.Top((RectTransform)back.transform, 0f, 430f, 480f, 120f);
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
        searchText.text = string.Empty;
        Show(search);
    }

    private void UpdateOnline()
    {
        PollFriends();

        if (search.activeSelf)
        {
            if (session.Online == GameSession.OnlineState.Searching)
            {
                string who = waitingFriend ? "Do'stingiz kutilmoqda"
                    : session.OnlineSize == 4 ? "3 ta raqib kutilmoqda" : "Raqib qidirilmoqda";
                searchText.text = L.T(who) + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3)
                    + "\n" + L.F("{0} soniya", session.SearchSeconds);
            }
            else if (session.Online == GameSession.OnlineState.Playing)
            {
                ShowGame();
            }
            else if (session.Online == GameSession.OnlineState.Failed)
            {
                searchText.text = L.T(session.OnlineError);
            }
        }
        else if (session.Online == GameSession.OnlineState.Failed)
        {
            // o'yin paytida uzildi: sababi ko'rsatiladi
            string reason = session.OnlineError; // ShowMenu online holatini tozalaydi
            ShowMenu();
            searchText.text = L.T(reason);
            Show(search);
        }
    }
}
