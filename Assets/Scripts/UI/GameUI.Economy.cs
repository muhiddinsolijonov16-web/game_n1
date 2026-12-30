using Game.View;

// Serverdagi balans bilan moslashtirish.
public sealed partial class GameUI
{
    private bool buying;

    // Serverdagi holatni oladi va ochiq ekranni yangilaydi. Internet bo'lmasa, eski nusxa qoladi
    private async void SyncEconomy()
    {
        bool online = await PlayerProfile.Sync();
        if (this == null) return;

        if (topBar.activeSelf) RefreshTopBar();
        if (menu.activeSelf) RefreshMenu();
        if (profile.activeSelf) RefreshProfile();
        if (quests.activeSelf) RefreshQuests();
        if (lab.activeSelf) RefreshLab();
        if (castles.activeSelf) RefreshCastles();
        if (online) return;

        string note = L.T("Internet yo'q: xarid qilib bo'lmaydi");
        if (lab.activeSelf) labNote.text = note;
        if (shop.activeSelf) shopNote.text = note;
        if (castles.activeSelf) castleNote.text = note;
        if (quests.activeSelf) questNote.text = L.T("Internet yo'q: mukofot olib bo'lmaydi");
    }
}
