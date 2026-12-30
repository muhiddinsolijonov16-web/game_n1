using System;
using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Kunlik vazifalar: har kuni 00:00 da (Toshkent vaqti) yangilanadi.
public sealed partial class GameUI
{
    private GameObject quests;
    private Text questTimer;
    private Text questNote;
    private readonly Text[] questCounts = new Text[Economy.QuestCount];
    private readonly Image[] questBars = new Image[Economy.QuestCount];
    private readonly Button[] questButtons = new Button[Economy.QuestCount + 1];
    private bool claiming;
    private float nextQuestTick;
    private int questDay;

    private static readonly string[] QuestIcons = { "ic_rifles", "ic_watch", "ic_trophy", "ic_globe" };
    private static readonly string[] QuestTexts =
    {
        "{0} ta jangda qatnashing",
        "{0} daqiqa o'yinda bo'ling",
        "{0} ta jangda g'alaba qozoning",
        "{0} ta online jang o'ynang"
    };

    private void BuildQuests()
    {
        RectTransform w = Window("Kunlik vazifalar", L.T("KUNLIK VAZIFALAR"), 1550f, out quests, ShowMenu);

        Image clock = UIKit.Panel(w, "row");
        UIKit.Top(clock.rectTransform, 0f, 222f, 930f, 110f);
        questTimer = UIKit.Fit(UIKit.Label(clock.transform, "", 40));
        UIKit.Stretch(questTimer.rectTransform, 20f, 6f, 20f, 6f);

        for (int i = 0; i < Economy.QuestCount; i++)
        {
            int quest = i;
            Image row = UIKit.Panel(w, "row");
            UIKit.Top(row.rectTransform, 0f, 394f + i * 214f, 930f, 202f);
            UIKit.Icon(row.transform, QuestIcons[i], -375f, 101f, 130f);

            Text text = UIKit.Fit(UIKit.Label(row.transform, L.F(QuestTexts[i], Economy.QuestTargets[i]), 38,
                TextAnchor.MiddleLeft));
            UIKit.Top(text.rectTransform, -55f, 62f, 470f, 100f);

            RectTransform bar = UIKit.Node(row.transform, "Jarayon");
            UIKit.Top(bar, -55f, 146f, 470f, 48f);
            questBars[i] = UIKit.Bar(bar, new Color(0.25f, 0.65f, 0.25f, 1f));
            questCounts[i] = UIKit.Label(bar, "", 32);
            UIKit.Stretch(questCounts[i].rectTransform);

            Reward(row.transform, 320f, 46f, Economy.QuestRewards[i]);
            questButtons[i] = UIKit.TextButton(row.transform, "btn_blue", "", 38, () => OnQuest(quest));
            UIKit.Top((RectTransform)questButtons[i].transform, 320f, 134f, 250f, 92f);
        }

        Image chest = UIKit.Panel(w, "btn_dark");
        UIKit.Top(chest.rectTransform, 0f, 1330f, 930f, 250f);
        UIKit.Icon(chest.transform, "ic_chest", -310f, 125f, 220f);
        Text info = UIKit.Fit(UIKit.Label(chest.transform,
            L.T("Barcha vazifalarni bajaring va sandiqni oling!"), 36));
        UIKit.Top(info.rectTransform, 0f, 125f, 370f, 160f);
        Reward(chest.transform, 320f, 66f, Economy.QuestRewards[Economy.QuestChest]);
        questButtons[Economy.QuestChest] = UIKit.TextButton(chest.transform, "btn_gold", "", 38,
            () => OnQuest(Economy.QuestChest));
        UIKit.Top((RectTransform)questButtons[Economy.QuestChest].transform, 320f, 164f, 250f, 96f);

        questNote = UIKit.Fit(UIKit.Label(w, "", 32));
        questNote.color = UIKit.Gold;
        UIKit.Top(questNote.rectTransform, 0f, 1496f, 900f, 60f);
    }

    private void Reward(Transform parent, float x, float y, int amount)
    {
        UIKit.Icon(parent, "coin", x - 56f, y, 56f);
        Text text = UIKit.Label(parent, "+" + amount, 40, TextAnchor.MiddleLeft);
        text.color = UIKit.Gold;
        UIKit.Top(text.rectTransform, x + 44f, y, 130f, 52f);
    }

    private void ShowQuests()
    {
        Open(quests);
        questNote.text = string.Empty;
        RefreshQuests();
        SyncEconomy();
    }

    private void RefreshQuests()
    {
        questDay = Economy.DayOf(DateTime.UtcNow);
        bool allClaimed = true;
        for (int i = 0; i < Economy.QuestCount; i++)
        {
            bool claimed = PlayerProfile.QuestClaimed(i);
            // boshqa qurilmada olingan bo'lsa ham to'liq ko'rinadi
            int progress = claimed ? Economy.QuestTargets[i] : PlayerStats.QuestProgress(i);
            questCounts[i].text = progress + " / " + Economy.QuestTargets[i];
            UIKit.SetBar(questBars[i], progress / (float)Economy.QuestTargets[i]);
            bool done = progress >= Economy.QuestTargets[i];
            allClaimed &= claimed;

            Paint(questButtons[i], claimed ? "Olindi" : done ? "Olish" : "O'YNASH",
                claimed ? "btn_green" : done ? "btn_gold" : "btn_blue", !claimed);
        }

        bool chestClaimed = PlayerProfile.QuestClaimed(Economy.QuestChest);
        Paint(questButtons[Economy.QuestChest], chestClaimed ? "Olindi" : "Olish",
            chestClaimed ? "btn_green" : allClaimed ? "btn_gold" : "btn_dark", allClaimed && !chestClaimed);
    }

    private static void Paint(Button button, string label, string art, bool active)
    {
        UIKit.Skin(button, art);
        UIKit.TextOf(button).text = L.T(label);
        button.interactable = active;
    }

    // Yangilanishgacha qolgan vaqt
    private void UpdateQuests()
    {
        if (!quests.activeSelf || Time.unscaledTime < nextQuestTick) return;
        nextQuestTick = Time.unscaledTime + 0.5f;

        DateTime local = DateTime.UtcNow.AddHours(5);
        TimeSpan left = local.Date.AddDays(1) - local;
        questTimer.text = L.T("Yangilanish vaqti") + ":  <color=#FFCC33>"
            + string.Format("{0:00}:{1:00}:{2:00}", (int)left.TotalHours, left.Minutes, left.Seconds) + "</color>";
        if (questDay != Economy.DayOf(DateTime.UtcNow)) RefreshQuests();
    }

    private async void OnQuest(int quest)
    {
        bool done = quest == Economy.QuestChest || PlayerStats.QuestDone(quest);
        if (!done)
        {
            Open(modes);
            return;
        }

        if (claiming) return;
        claiming = true;
        questNote.text = L.T("Kutilmoqda...");
        string error = await PlayerProfile.ClaimQuest(quest);
        if (this == null) return;

        claiming = false;
        questNote.text = L.T(error ?? string.Empty);
        if (error == null) GameAudio.Play("coin");
        RefreshQuests();
        RefreshTopBar();
    }
}
