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
        Button online = CreateButton(area, "Online tugmasi", "Online o'ynash", ButtonColor, 44, OnOnline);
        Place((RectTransform)online.transform, new Vector2(0.5f, 0f), new Vector2(0f, 610f), new Vector2(460f, 100f));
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

    private void OnOnline()
    {
        session.SearchOnline();
        matchStarted = false;
        session.Paused = true;
        menu.SetActive(false);
        result.SetActive(false);
        hud.SetActive(false);
        search.SetActive(true);
    }

    private void UpdateOnline()
    {
        if (search.activeSelf)
        {
            if (session.Online == GameSession.OnlineState.Searching)
            {
                searchText.text = "Raqib qidirilmoqda" + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);
            }
            else if (session.Online == GameSession.OnlineState.Playing)
            {
                search.SetActive(false);
                ShowGame();
            }
            else if (session.Online == GameSession.OnlineState.Failed)
            {
                searchText.text = "Serverga ulanib bo'lmadi";
            }
        }
        else if (session.Online == GameSession.OnlineState.Failed)
        {
            // o'yin paytida uzildi: menyuga qaytamiz
            ShowMenu();
            search.SetActive(true);
            searchText.text = "Aloqa uzildi";
        }
    }
}
