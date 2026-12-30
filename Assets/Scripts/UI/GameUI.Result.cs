using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Natija ekrani: g'alaba/mag'lubiyat, yulduzlar va mukofot.
public sealed partial class GameUI
{
    private GameObject result;
    private Image resultPanel;
    private Text resultTitle;
    private Text resultInfo;
    private Text resultReward;
    private GameObject resultCoin;
    private readonly Image[] resultStars = new Image[3];
    private Button nextButton;
    private Button againButton;
    private Button listButton;
    private GameObject fireworks;
    private int earnedStars;

    private void BuildResult()
    {
        Image dim = UIKit.Box(safeRoot, "Natija ekrani", new Color(0.02f, 0.05f, 0.12f, 0.80f));
        dim.raycastTarget = true;
        UIKit.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
        result = dim.gameObject;
        var center = new Vector2(0.5f, 0.5f);

        resultPanel = UIKit.Box(dim.transform, "Oyna", Color.white);
        UIKit.Place(resultPanel.rectTransform, center, 0f, 0f, 780f, 1060f);

        resultTitle = UIKit.Fit(UIKit.Label(dim.transform, "", 92));
        UIKit.Place(resultTitle.rectTransform, center, 0f, 290f, 700f, 150f);

        for (int i = 0; i < 3; i++)
        {
            resultStars[i] = UIKit.Box(dim.transform, "Yulduz", Color.white);
            float size = i == 1 ? 150f : 120f;
            UIKit.Place(resultStars[i].rectTransform, center, (i - 1) * 160f, i == 1 ? 135f : 115f, size, size);
        }

        resultInfo = UIKit.Label(dim.transform, "", 44);
        UIKit.Place(resultInfo.rectTransform, center, 0f, 12f, 680f, 120f);

        resultReward = UIKit.Label(dim.transform, "", 56, TextAnchor.MiddleRight);
        resultReward.color = UIKit.Gold;
        UIKit.Place(resultReward.rectTransform, center, -120f, -55f, 240f, 70f);
        Image coin = UIKit.Box(resultReward.transform, "Tanga", Color.white);
        coin.sprite = UIKit.Art("coin");
        UIKit.Place(coin.rectTransform, new Vector2(1f, 0.5f), 50f, 0f, 66f, 66f);
        resultCoin = coin.gameObject;

        nextButton = UIKit.TextButton(dim.transform, "btn_gold", L.T("Keyingi level"), 50, () => OnLevel(session.Level + 1));
        againButton = UIKit.TextButton(dim.transform, "btn_blue", L.T("Qayta o'ynash"), 50, OnNewGame);
        listButton = UIKit.TextButton(dim.transform, "btn_dark", L.T("Levellar"), 50, OnResultList);
        foreach (Button button in new[] { nextButton, againButton, listButton })
            UIKit.Place((RectTransform)button.transform, center, 0f, 0f, 580f, 116f);

        RectTransform sky = UIKit.Node(dim.transform, "Salyut");
        UIKit.Stretch(sky);
        sky.gameObject.AddComponent<Fireworks>();
        fireworks = sky.gameObject;
        fireworks.SetActive(false);
        result.SetActive(false);
    }

    private void ShowResult()
    {
        bool won = session.HumanWon && !session.HumanEliminated;
        bool online = session.IsOnlineMatch;
        bool draw = !session.HumanEliminated && !won && session.WinnerId < 0;
        resultTitle.text = L.T(won ? "G'ALABA!" : draw ? "DURANG" : "MAG'LUBIYAT");

        for (int i = 0; i < 3; i++)
        {
            resultStars[i].gameObject.SetActive(!online);
            resultStars[i].sprite = UIKit.Art(i < earnedStars ? "star_on" : "star_off");
        }

        resultInfo.text = L.F("Sizning hududingiz: {0}%", session.ControlPercent(session.HumanPlayerId));
        if (online)
            resultInfo.text += "\n" + L.F("Reyting: {0}", session.OnlineRatingChange.ToString("+0;-0;0"));

        int reward = online ? session.OnlineCoins : PlayerProfile.LastWinReward;
        resultReward.gameObject.SetActive(won && reward > 0);
        resultReward.text = "+" + reward;
        resultPanel.sprite = UIKit.Art(won ? "res_win" : "res_lose");

        bool hasNext = !online && won && session.Level < LevelCatalog.LevelCount;
        nextButton.gameObject.SetActive(hasNext);
        UIKit.TextOf(listButton).text = L.T(online ? "Menyu" : "Levellar");
        ((RectTransform)nextButton.transform).anchoredPosition = new Vector2(0f, -150f);
        ((RectTransform)againButton.transform).anchoredPosition = new Vector2(0f, hasNext ? -280f : -190f);
        ((RectTransform)listButton.transform).anchoredPosition = new Vector2(0f, hasNext ? -410f : -340f);

        Show(result);
        hud.SetActive(true); // natija ortida jang maydoni ko'rinib tursin

        GameAudio.StopMusic();
        if (won)
        {
            GameAudio.Play("win");
            GameAudio.Play("firework");
        }
        fireworks.SetActive(won);
    }

    private void OnResultList()
    {
        if (session.IsOnlineMatch) ShowMenu();
        else ShowLevels();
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
}
