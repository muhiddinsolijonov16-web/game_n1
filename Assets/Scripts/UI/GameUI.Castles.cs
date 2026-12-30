using Game.View;
using UnityEngine;
using UnityEngine.UI;

// Qal'alar: ko'rinishlarni ko'rish, sotib olish va tanlash uchun alohida bo'lim.
public sealed partial class GameUI
{
    private GameObject castles;
    private readonly Image[] skinCards = new Image[9];
    private readonly Text[] skinTexts = new Text[9];
    private RawImage castlePreview;
    private Text castleName;
    private Text castleNote;
    private Button castleAction;
    private Button castleShop;
    private int viewedSkin;

    private void BuildCastles()
    {
        RectTransform w = Window("Qal'alar", L.T("QAL'ALAR"), 1700f, out castles, ShowMenu);

        // tepada: ko'rilayotgan qal'a katta holda
        castlePreview = CastlePicture(w, 0f, 390f, 360f, 390f);
        castleName = UIKit.Fit(UIKit.Label(w, "", 52));
        UIKit.Top(castleName.rectTransform, 0f, 610f, 800f, 70f);

        castleAction = UIKit.TextButton(w, "btn_gold", "", 46, OnCastleAction);
        UIKit.Top((RectTransform)castleAction.transform, 0f, 700f, 520f, 104f);

        castleNote = UIKit.Fit(UIKit.Label(w, "", 32));
        castleNote.color = UIKit.Gold;
        UIKit.Top(castleNote.rectTransform, -150f, 790f, 600f, 64f);

        // pul yetmasa ko'rinadi
        castleShop = UIKit.TextButton(w, "btn_blue", L.T("Do'konga o'tish"), 32, OpenShopForCastle);
        UIKit.Top((RectTransform)castleShop.transform, 320f, 790f, 300f, 74f);

        int count = Mathf.Min(PlayerProfile.SkinNames.Length, skinCards.Length);
        for (int i = 0; i < count; i++)
        {
            int skin = i;
            Image card = UIKit.Panel(w, "row");
            UIKit.Top(card.rectTransform, (i % 3 - 1) * 312f, 980f + (i / 3) * 280f, 300f, 270f);
            UIKit.Clickable(card, () => ViewSkin(skin));
            skinCards[i] = card;

            CastlePicture(card.transform, 0f, 112f, 170f, 184f).texture = SkinTexture(i);
            skinTexts[i] = UIKit.Fit(UIKit.Label(card.transform, "", 34));
            UIKit.Top(skinTexts[i].rectTransform, 0f, 232f, 270f, 50f);
        }
    }

    private static RawImage CastlePicture(Transform parent, float x, float y, float width, float height)
    {
        RectTransform holder = UIKit.Node(parent, "Qal'a");
        UIKit.Top(holder, x, y, width, height);
        RawImage image = holder.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        return image;
    }

    private static Texture2D SkinTexture(int skin) => Resources.Load<Texture2D>("Bases/base_" + skin);

    private void ShowCastles()
    {
        Open(castles);
        castleNote.text = string.Empty;
        viewedSkin = PlayerProfile.Skin;
        RefreshCastles();
        SyncEconomy();
    }

    private void ViewSkin(int skin)
    {
        viewedSkin = skin;
        castleNote.text = string.Empty;
        RefreshCastles();
    }

    private static string PriceText(int skin) =>
        L.F(skin == PlayerProfile.MilitarySkin ? "{0} Olmos" : "{0} Tanga", PlayerProfile.SkinPrice(skin));

    private static bool CanAfford(int skin)
    {
        int money = skin == PlayerProfile.MilitarySkin ? PlayerProfile.Gems : PlayerProfile.Coins;
        return money >= PlayerProfile.SkinPrice(skin);
    }

    private void RefreshCastles()
    {
        int count = Mathf.Min(PlayerProfile.SkinNames.Length, skinCards.Length);
        for (int i = 0; i < count; i++)
        {
            bool selected = PlayerProfile.Skin == i;
            bool bought = PlayerProfile.IsBought(i);
            skinTexts[i].text = selected ? L.T("Tanlangan") : bought ? L.T("Tanlash") : PriceText(i);
            skinTexts[i].color = selected ? UIKit.Green : bought ? Color.white : UIKit.Gold;
            skinCards[i].sprite = UIKit.Art(i == viewedSkin ? "btn_gold" : "row");
        }

        bool worn = PlayerProfile.Skin == viewedSkin;
        bool owned = PlayerProfile.IsBought(viewedSkin);
        castlePreview.texture = SkinTexture(viewedSkin);
        castleName.text = L.T(PlayerProfile.SkinNames[viewedSkin]);
        UIKit.TextOf(castleAction).text = worn ? L.T("Tanlangan")
            : owned ? L.T("Tanlash")
            : L.T("Sotib olish") + "  •  " + PriceText(viewedSkin);
        UIKit.Skin(castleAction, worn ? "btn_dark" : owned ? "btn_green" : "btn_gold");
        castleAction.interactable = !worn;
        castleShop.gameObject.SetActive(!owned && !CanAfford(viewedSkin));
    }

    private void OpenShopForCastle()
    {
        int tab = viewedSkin == PlayerProfile.MilitarySkin ? 0 : 1; // 0 - olmos, 1 - tanga
        ShowShop();
        ShowShopTab(tab);
    }

    private async void OnCastleAction()
    {
        int skin = viewedSkin;

        // sotib olingan ko'rinish internetsiz ham kiyiladi
        if (PlayerProfile.TryWear(skin))
        {
            GameAudio.Play("coin");
            castleNote.text = string.Empty;
            RefreshCastles();
            return;
        }

        if (buying) return;
        buying = true;
        castleNote.text = L.T("Kutilmoqda...");
        string error = await PlayerProfile.BuySkin(skin);
        if (this == null) return;

        buying = false;
        castleNote.text = L.T(error ?? string.Empty);
        if (error == null) GameAudio.Play("coin");
        RefreshCastles();
        RefreshTopBar();
    }
}
