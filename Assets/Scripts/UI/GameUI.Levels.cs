using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Level tanlash: 20 ta level, har birida 0-3 yulduz.
public sealed partial class GameUI
{
    private GameObject levels;
    private readonly Button[] levelButtons = new Button[LevelCatalog.LevelCount];
    private readonly Text[] levelNumbers = new Text[LevelCatalog.LevelCount];
    private readonly GameObject[] levelLocks = new GameObject[LevelCatalog.LevelCount];
    private readonly Image[,] levelStars = new Image[LevelCatalog.LevelCount, 3];
    private Text totalStars;

    private void BuildLevels()
    {
        RectTransform root = Screen_("Level tanlash", out levels);

        Button back = UIKit.TextButton(root, "btn_dark", L.T("Orqaga"), 34, () => Open(modes));
        UIKit.Place((RectTransform)back.transform, new Vector2(0f, 1f), 160f, -46f, 270f, 84f);

        RectTransform holder = UIKit.Node(root, "To'r joyi");
        UIKit.Stretch(holder, 0f, 20f, 0f, 100f);
        RectTransform grid = UIKit.Node(holder, "To'r");
        UIKit.Place(grid, new Vector2(0.5f, 0.5f), 0f, 0f, 1060f, 1420f);
        grid.gameObject.AddComponent<FitScale>();

        UIKit.Title(grid, L.T("LEVEL TANLASH"), 75f, 640f);

        // har qator orqasida yo'l chizig'i
        for (int row = 0; row < 4; row++)
        {
            Image road = UIKit.Box(grid, "Yo'l", new Color(1f, 0.72f, 0.2f, 0.55f));
            UIKit.Top(road.rectTransform, 0f, 300f + row * 245f, 830f, 14f);
        }

        for (int i = 0; i < LevelCatalog.LevelCount; i++)
        {
            int number = i + 1;
            float x = (i % 5 - 2) * 208f;
            float y = 300f + (i / 5) * 245f;

            Image plate = UIKit.Box(grid, "Level " + number, Color.white);
            UIKit.Top(plate.rectTransform, x, y, 180f, 202f);
            levelButtons[i] = UIKit.Clickable(plate, () => OnLevel(number));

            levelNumbers[i] = UIKit.Label(plate.transform, number.ToString(), 70);
            UIKit.Top(levelNumbers[i].rectTransform, 0f, 88f, 160f, 90f);
            levelLocks[i] = UIKit.Icon(plate.transform, "ic_lock", 0f, 70f, 66f).gameObject;

            for (int s = 0; s < 3; s++)
                levelStars[i, s] = UIKit.Icon(plate.transform, "star_off",
                    (s - 1) * 50f, s == 1 ? 164f : 154f, s == 1 ? 62f : 52f);
        }

        Image total = UIKit.Panel(grid, "row");
        UIKit.Top(total.rectTransform, 0f, 1310f, 520f, 130f);
        UIKit.Icon(total.transform, "star_on", -180f, 65f, 90f);
        totalStars = UIKit.Fit(UIKit.Label(total.transform, "", 42));
        UIKit.Top(totalStars.rectTransform, 50f, 65f, 360f, 100f);
    }

    private void ShowLevels()
    {
        if (session.Online != GameSession.OnlineState.Off)
        {
            ShowMenu();
            return;
        }

        for (int i = 0; i < LevelCatalog.LevelCount; i++)
        {
            bool open = LevelProgress.IsUnlocked(i + 1);
            int stars = LevelProgress.Stars(i + 1);
            levelButtons[i].interactable = open;
            var plate = (Image)levelButtons[i].targetGraphic;
            plate.sprite = UIKit.Art(open ? "plate_open" : "plate_locked");

            // yopiq levelda qulf va pastda raqam turadi
            levelLocks[i].SetActive(!open);
            UIKit.Top(levelNumbers[i].rectTransform, 0f, open ? 88f : 142f, 160f, 90f);
            levelNumbers[i].fontSize = open ? 70 : 52;
            for (int s = 0; s < 3; s++)
            {
                levelStars[i, s].gameObject.SetActive(open);
                levelStars[i, s].sprite = UIKit.Art(s < stars ? "star_on" : "star_off");
            }
        }

        totalStars.text = L.T("Jami yulduzlar") + ": <color=#FFCC33>" + LevelProgress.TotalStars
            + "</color> / " + LevelCatalog.LevelCount * 3;
        Open(levels);
    }

    private void OnLevel(int number)
    {
        session.StartLevel(number);
        ShowGame();
    }
}
