using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Rejim tanlash: 1 vs 1, 1 vs 3 (hamma o'zi uchun) va botga qarshi.
public sealed partial class GameUI
{
    private GameObject modes;
    private int mode = 2; // 0 = 1vs1, 1 = 1vs3, 2 = botlar
    private readonly Image[] modeGlow = new Image[3];
    private readonly GameObject[] modeCheck = new GameObject[3];
    private Text modeInfo;

    private static readonly string[] ModeNames = { "1 vs 1", "1 vs 3", "BOTGA QARSHI" };
    private static readonly string[] ModeArt = { "mode1v1", "mode1v3", "modebot" };
    private static readonly string[] ModeIcons = { "ic_two", "ic_four", "ic_bot" };
    private static readonly string[] ModeInfos =
    {
        "Online duel: siz va bitta raqib",
        "Online: hamma o'zi uchun, 4 o'yinchi",
        "Offline: cheksiz level"
    };

    private void BuildModes()
    {
        RectTransform root = Screen_("Rejim tanlash", out modes);

        Button back = UIKit.TextButton(root, "btn_dark", L.T("Orqaga"), 34, ShowMenu);
        UIKit.Place((RectTransform)back.transform, new Vector2(0f, 1f), 160f, -46f, 270f, 84f);

        UIKit.Title(root, L.T("O'YIN REJIMINI TANLANG"), 180f, 780f);

        var bottom = new Vector2(0.5f, 0f);
        Button play = UIKit.TextButton(root, "btn_gold", L.T("O'YNASH"), 90, OnModePlay);
        UIKit.Place((RectTransform)play.transform, bottom, 0f, 700f, 660f, 170f);

        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Image glow = UIKit.Panel(root, "btn_dark");
            UIKit.Place(glow.rectTransform, bottom, (i - 1) * 350f, 330f, 334f, 480f);
            UIKit.Clickable(glow, () => SelectMode(index));
            modeGlow[i] = glow;

            Image art = UIKit.Box(glow.transform, "Rasm", Color.white);
            art.sprite = UIKit.Art(ModeArt[i]);
            UIKit.Top(art.rectTransform, 0f, 160f, 300f, 270f);

            Image icon = UIKit.Box(glow.transform, "Belgi", Color.white);
            icon.sprite = UIKit.Art(ModeIcons[i]);
            icon.preserveAspect = true;
            UIKit.Top(icon.rectTransform, 0f, 340f, 90f, 75f);

            Text name = UIKit.Fit(UIKit.Label(glow.transform, L.T(ModeNames[i]), 46));
            UIKit.Top(name.rectTransform, 0f, 424f, 296f, 70f);

            Image check = UIKit.Panel(glow.transform, "btn_gold");
            UIKit.Top(check.rectTransform, 138f, 22f, 76f, 76f);
            UIKit.Icon(check.transform, "ic_check", 0f, 38f, 46f);
            modeCheck[i] = check.gameObject;
        }

        modeInfo = UIKit.Fit(UIKit.Label(root, "", 36));
        UIKit.Place(modeInfo.rectTransform, bottom, 0f, 48f, 1000f, 70f);
        SelectMode(mode);
    }

    private void SelectMode(int index)
    {
        mode = index;
        for (int i = 0; i < 3; i++)
        {
            modeGlow[i].sprite = UIKit.Art(i == mode ? "btn_gold" : "btn_dark");
            modeCheck[i].SetActive(i == mode);
        }
        modeInfo.text = L.T(ModeInfos[mode]);
    }

    private void OnModePlay()
    {
        if (mode == 2)
        {
            OnLevel(LevelProgress.Unlocked);
            return;
        }

        OnOnline(mode == 0 ? 2 : 4);
    }
}
