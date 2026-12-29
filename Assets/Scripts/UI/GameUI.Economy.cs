using Game.View;
using UnityEngine;
using UnityEngine.UI;

// GameUI'ning iqtisod qismi: serverdan xarid qilish va balansni yangilash.
public sealed partial class GameUI
{
    private Text labNote;
    private Text shopNote;
    private bool buying;

    private void RefreshBalance()
    {
        menuCoinText.text = PlayerProfile.Coins.ToString("N0").Replace(",", " ");
        menuGemText.text = PlayerProfile.Gems.ToString();
    }

    // Serverdagi holatni oladi va ochiq ekranni yangilaydi. Internet bo'lmasa, eski nusxa qoladi
    private async void SyncEconomy()
    {
        bool online = await PlayerProfile.Sync();
        if (this == null) return;

        RefreshBalance();
        if (profile.activeSelf) RefreshProfile();
        if (shop.activeSelf) RefreshShop();
        if (online) return;
        labNote.text = shopNote.text = "Internet yo'q: xarid qilib bo'lmaydi";
    }

    private async void OnBuyUpgrade(PlayerProfile.Upgrade upgrade)
    {
        if (buying) return;
        buying = true;
        labNote.text = "Kutilmoqda...";
        string error = await PlayerProfile.Buy(upgrade);
        if (this == null) return;

        buying = false;
        labNote.text = error ?? string.Empty;
        if (error == null) GameAudio.Play("upgrade");
        RefreshProfile();
    }

    private async void OnSkin(int skin)
    {
        // sotib olingan skin internetsiz ham kiyiladi
        if (PlayerProfile.TryWear(skin))
        {
            GameAudio.Play("coin");
            shopNote.text = string.Empty;
            RefreshShop();
            return;
        }

        if (buying) return;
        buying = true;
        shopNote.text = "Kutilmoqda...";
        string error = await PlayerProfile.BuySkin(skin);
        if (this == null) return;

        buying = false;
        shopNote.text = error ?? string.Empty;
        if (error == null) GameAudio.Play("coin");
        RefreshShop();
    }
}
