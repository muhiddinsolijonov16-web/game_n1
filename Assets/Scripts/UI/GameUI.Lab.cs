using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Laboratoriya: askar, tank va raketa kuchaytirishlari.
public sealed partial class GameUI
{
    private GameObject lab;
    private Text labNote;
    private readonly Text[] labInfo = new Text[5];
    private readonly Image[,] labPips = new Image[5, Economy.MaxLevel];
    private readonly Button[] labButtons = new Button[5];
    private readonly GameObject[] labCoins = new GameObject[5];

    private static readonly string[] LabIcons = { "sel_soldier", "sel_soldier", "sel_tank", "sel_rocket", "ic_chest" };
    private static readonly string[] LabNames = { "Askar tezligi", "Boshlang'ich askarlar", "Tank kuchi", "Raketa kuchi", "Qal'a sig'imi" };

    private void BuildLab()
    {
        RectTransform w = Window("Laboratoriya", L.T("LABORATORIYA"), 1620f, out lab, ShowMenu);

        for (int i = 0; i < labButtons.Length; i++)
        {
            var upgrade = (PlayerProfile.Upgrade)i;
            Image row = UIKit.Panel(w, "row");
            UIKit.Top(row.rectTransform, 0f, 296f + i * 260f, 930f, 244f);
            UIKit.Icon(row.transform, LabIcons[i], -360f, 122f, 170f);

            Text name = UIKit.Fit(UIKit.Label(row.transform, L.T(LabNames[i]), 38, TextAnchor.MiddleLeft));
            UIKit.Top(name.rectTransform, -50f, 52f, 410f, 60f);
            labInfo[i] = UIKit.Label(row.transform, "", 36, TextAnchor.MiddleLeft);
            labInfo[i].color = UIKit.Green;
            UIKit.Top(labInfo[i].rectTransform, -50f, 116f, 410f, 52f);
            for (int p = 0; p < Economy.MaxLevel; p++)
            {
                labPips[i, p] = UIKit.Box(row.transform, "Daraja", Color.white);
                UIKit.Top(labPips[i, p].rectTransform, -218f + p * 80f, 184f, 70f, 24f);
            }

            labButtons[i] = UIKit.TextButton(row.transform, "btn_gold", "", 40, () => OnBuyUpgrade(upgrade));
            UIKit.Top((RectTransform)labButtons[i].transform, 310f, 122f, 270f, 120f);
            labCoins[i] = UIKit.Icon(labButtons[i].transform, "coin", -88f, 60f, 56f).gameObject;
        }

        labNote = UIKit.Fit(UIKit.Label(w, "", 32));
        labNote.color = UIKit.Gold;
        UIKit.Top(labNote.rectTransform, 0f, 1570f, 900f, 60f);
    }

    private void ShowLab()
    {
        Open(lab);
        labNote.text = string.Empty;
        RefreshLab();
        SyncEconomy();
    }

    private void RefreshLab()
    {
        for (int i = 0; i < labButtons.Length; i++)
        {
            var upgrade = (PlayerProfile.Upgrade)i;
            int level = PlayerProfile.LevelOf(upgrade);
            bool weapon = upgrade == PlayerProfile.Upgrade.Tank || upgrade == PlayerProfile.Upgrade.Rocket;
            int maxLevel = Economy.MaxOf(i);
            labInfo[i].text = weapon && !PlayerProfile.IsOpen(upgrade) ? L.T("Yopiq")
                : upgrade == PlayerProfile.Upgrade.Speed
                    ? "+" + Mathf.RoundToInt(level * PlayerProfile.SpeedStep * 100f) + "%"
                : upgrade == PlayerProfile.Upgrade.StartHp ? (Economy.BaseSoldiers + level) + " / " + Economy.SoldierLimit
                : upgrade == PlayerProfile.Upgrade.Capacity ? (Economy.BaseCapacity + PlayerProfile.CapacityBonus) + " / " + Economy.SoldierLimit
                : PlayerProfile.DamageOf(upgrade == PlayerProfile.Upgrade.Tank
                    ? PlayerProfile.Weapon.Tank : PlayerProfile.Weapon.Rocket).ToString();

            for (int p = 0; p < Economy.MaxLevel; p++)
            {
                labPips[i, p].gameObject.SetActive(maxLevel == Economy.MaxLevel);
                labPips[i, p].color = p < level ? UIKit.Gold : new Color(0f, 0f, 0f, 0.5f);
            }

            bool max = level >= maxLevel;
            bool price = !max;
            int cost = price ? PlayerProfile.PriceOf(upgrade) : 0;

            UIKit.Skin(labButtons[i], max ? "btn_green" : PlayerProfile.Coins >= cost ? "btn_gold" : "btn_dark");
            Text text = UIKit.TextOf(labButtons[i]);
            text.text = max ? L.T("To'liq") : Number(cost);
            UIKit.Stretch(text.rectTransform, price ? 80f : 24f, 8f, 24f, 8f);
            labCoins[i].SetActive(price);
            labButtons[i].interactable = !max;
        }
    }

    private async void OnBuyUpgrade(PlayerProfile.Upgrade upgrade)
    {
        // sig'im yoki tanga yetmasa, sababi aytiladi
        if (!Economy.FitsCapacity((int)upgrade, PlayerProfile.Server.Levels))
        {
            labNote.text = L.T("Avval qal'a sig'imini oshiring");
            return;
        }
        if (PlayerProfile.Coins < PlayerProfile.PriceOf(upgrade))
        {
            labNote.text = L.T("Tanga yetarli emas");
            return;
        }

        if (buying) return;
        buying = true;
        labNote.text = L.T("Kutilmoqda...");
        string error = await PlayerProfile.Buy(upgrade);
        if (this == null) return;

        buying = false;
        labNote.text = L.T(error ?? string.Empty);
        if (error == null) GameAudio.Play("upgrade");
        RefreshLab();
        RefreshTopBar();
    }
}
