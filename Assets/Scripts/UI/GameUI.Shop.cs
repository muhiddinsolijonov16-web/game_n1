using Game.Core;
using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Do'kon: olmos paketlari va tanga almashtirish.
public sealed partial class GameUI
{
    private GameObject shop;
    private Text shopNote;
    private readonly Button[] shopTabs = new Button[2];
    private readonly GameObject[] shopPages = new GameObject[2];

    private readonly Button[] packButtons = new Button[Economy.GemPackSizes.Length];

    private void BuildShop()
    {
        RectTransform w = Window("Do'kon", L.T("DO'KON"), 1640f, out shop, ShowMenu);

        string[] tabs = { "Olmos", "Tanga" };
        for (int i = 0; i < 2; i++)
        {
            int tab = i;
            shopTabs[i] = UIKit.TextButton(w, "btn_dark", L.T(tabs[i]), 40, () => ShowShopTab(tab));
            UIKit.Top((RectTransform)shopTabs[i].transform, (i - 0.5f) * 312f, 220f, 300f, 100f);

            RectTransform page = UIKit.Node(w, tabs[i] + " sahifasi");
            UIKit.Stretch(page);
            shopPages[i] = page.gameObject;
        }

        BuildGemPage((RectTransform)shopPages[0].transform);
        BuildCoinPage((RectTransform)shopPages[1].transform);

        shopNote = UIKit.Fit(UIKit.Label(w, "", 32));
        shopNote.color = UIKit.Gold;
        UIKit.Top(shopNote.rectTransform, 0f, 1590f, 920f, 60f);
        ShowShopTab(0);

        // til almashganda interfeys qayta quriladi: ikki marta obuna bo'lmaslik uchun avval uzamiz
        GemStore.Changed -= RefreshGems;
        GemStore.Changed += RefreshGems;
        GemStore.Init();
        RefreshGems();
    }

    // Olmos paketlari: narx Google Play'dan olinadi (har davlatda o'z valyutasida)
    private void BuildGemPage(RectTransform page)
    {
        for (int i = 0; i < Economy.GemPackSizes.Length; i++)
        {
            int pack = i;
            Image card = UIKit.Panel(page, "row");
            UIKit.Top(card.rectTransform, i % 2 == 0 ? -236f : 236f, 440f + (i / 2) * 312f, 458f, 300f);

            Text amount = UIKit.Label(card.transform, Number(Economy.GemPackSizes[i]), 46);
            amount.color = new Color(0.55f, 0.90f, 1f, 1f);
            UIKit.Top(amount.rectTransform, 0f, 40f, 400f, 56f);

            Image art = UIKit.Box(card.transform, "Rasm", Color.white);
            art.sprite = UIKit.Art("pack" + (i + 1));
            art.preserveAspect = true;
            UIKit.Top(art.rectTransform, 0f, 134f, 260f, 130f);

            packButtons[i] = UIKit.TextButton(card.transform, "btn_gold", "...", 36, () => OnBuyGems(pack));
            UIKit.Top((RectTransform)packButtons[i].transform, 0f, 244f, 390f, 86f);
        }

        ExchangeRow(page, 0, 1420f, "Tangani olmosga almashtiring");
    }

    private void OnBuyGems(int pack)
    {
        GemStore.Buy(pack);
        shopNote.text = L.T(GemStore.Message);
    }

    // do'kon holati o'zgarganda: narxlar, xabar va yuqoridagi balans yangilanadi
    private void RefreshGems()
    {
        if (this == null || shopNote == null) return;
        for (int i = 0; i < packButtons.Length; i++)
        {
            string price = GemStore.PriceOf(i);
            UIKit.TextOf(packButtons[i]).text = price ?? "...";
        }
        if (shop.activeSelf) shopNote.text = L.T(GemStore.Message);
        RefreshTopBar();
    }

    private void BuildCoinPage(RectTransform page)
    {
        for (int offer = 1; offer < Economy.ExchangeCoins.Length; offer++)
            ExchangeRow(page, offer, 420f + (offer - 1) * 270f, "Olmosni tangaga almashtiring");
    }

    private void ExchangeRow(RectTransform page, int offer, float y, string caption)
    {
        int coins = Economy.ExchangeCoins[offer];
        int gems = Economy.ExchangeGems[offer];
        bool buysGems = gems > 0;

        Image row = UIKit.Panel(page, "btn_dark");
        UIKit.Top(row.rectTransform, 0f, y, 930f, 250f);
        UIKit.Icon(row.transform, buysGems ? "ic_coins" : "pack1", -340f, 125f, 180f);

        Text info = UIKit.Fit(UIKit.Label(row.transform, L.T(caption), 34));
        UIKit.Top(info.rectTransform, -40f, 70f, 360f, 100f);
        string give = buysGems ? L.F("{0} Tanga", Number(-coins)) : L.F("{0} Olmos", Number(-gems));
        string get = buysGems ? L.F("{0} Olmos", Number(gems)) : L.F("{0} Tanga", Number(coins));
        Text deal = UIKit.Fit(UIKit.Label(row.transform, give + "  »  <color=#FFCC33>" + get + "</color>", 34));
        UIKit.Top(deal.rectTransform, -35f, 180f, 390f, 70f);

        Button swap = UIKit.TextButton(row.transform, "btn_gold", L.T("Almashtirish"), 36, () => OnExchange(offer));
        UIKit.Top((RectTransform)swap.transform, 300f, 125f, 290f, 100f);
    }

    private void ShowShop()
    {
        Open(shop);
        shopNote.text = string.Empty;
        GemStore.Retry(); // tasdiqlanmay qolgan xarid bo'lsa, qayta urinadi
        SyncEconomy();
    }

    private void ShowShopTab(int tab)
    {
        for (int i = 0; i < 2; i++)
        {
            shopPages[i].SetActive(i == tab);
            UIKit.Skin(shopTabs[i], i == tab ? "btn_gold" : "btn_dark");
        }
        shopNote.text = string.Empty;
    }

    private async void OnExchange(int offer)
    {
        if (buying) return;
        buying = true;
        shopNote.text = L.T("Kutilmoqda...");
        string error = await PlayerProfile.Exchange(offer);
        if (this == null) return;

        buying = false;
        shopNote.text = L.T(error ?? string.Empty);
        if (error == null) GameAudio.Play("coin");
        RefreshTopBar();
    }
}
