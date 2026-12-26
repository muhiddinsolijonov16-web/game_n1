using UnityEngine;

// O'yinchi profili: tanga va kuchaytirishlar (telefonda saqlanadi)
public static class PlayerProfile
{
    public enum Upgrade { Speed, StartHp, Tank, Rocket }
    public enum Weapon { Tank, Rocket }

    // SINOV rejimi: hammasi ochiq va bepul. Chiqarishdan oldin false qiling!
    public static readonly bool TestMode = true;

    public const int MaxLevel = 5;          // har bir kuchaytirishning eng yuqori darajasi
    public const float SpeedStep = 0.08f;   // har daraja tezlikka +8%
    public const int PriceStep = 30;        // narx: 30, 60, 90, 120, 150

    private const string CoinsKey = "coins";

    public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

    public static int LevelOf(Upgrade upgrade) =>
        Mathf.Clamp(PlayerPrefs.GetInt("upgrade_" + upgrade, 0), 0, MaxLevel);

    // Keyingi daraja narxi
    public static int PriceOf(Upgrade upgrade) => (LevelOf(upgrade) + 1) * PriceStep;

    public static float SpeedMultiplier => 1f + LevelOf(Upgrade.Speed) * SpeedStep;
    public static int BonusHp => LevelOf(Upgrade.StartHp);

    // Yutganda beriladigan tanga
    public static int RewardFor(int level) => 10 + level * 2;

    public static void AddCoins(int amount)
    {
        PlayerPrefs.SetInt(CoinsKey, Coins + Mathf.Max(0, amount));
        PlayerPrefs.Save();
    }

    // Askar to'liq bo'lsa tank, tank to'liq bo'lsa raketa ochiladi
    public static bool IsOpen(Upgrade upgrade)
    {
        if (TestMode) return true;
        if (upgrade == Upgrade.Tank)
            return LevelOf(Upgrade.Speed) == MaxLevel && LevelOf(Upgrade.StartHp) == MaxLevel;
        if (upgrade == Upgrade.Rocket)
            return IsOpen(Upgrade.Tank) && LevelOf(Upgrade.Tank) == MaxLevel;
        return true;
    }

    public static bool IsOpen(Weapon weapon) =>
        IsOpen(weapon == Weapon.Tank ? Upgrade.Tank : Upgrade.Rocket);

    public static int DamageOf(Weapon weapon) => weapon == Weapon.Tank
        ? 10 + LevelOf(Upgrade.Tank)
        : 25 + LevelOf(Upgrade.Rocket);

    // Qurol otilganda o'z qal'angizdan ayiriladigan askar
    public static int CostOf(Weapon weapon) => weapon == Weapon.Tank ? 8 : 10;

    public static int AmmoPrice(Weapon weapon) => weapon == Weapon.Tank ? 20 : 40;
    public static int Ammo(Weapon weapon) => PlayerPrefs.GetInt("ammo_" + weapon, 0);
    public static bool HasAmmo(Weapon weapon) => TestMode || Ammo(weapon) > 0;

    public static bool TryBuyAmmo(Weapon weapon)
    {
        int price = TestMode ? 0 : AmmoPrice(weapon);
        if (!IsOpen(weapon) || Coins < price) return false;

        PlayerPrefs.SetInt(CoinsKey, Coins - price);
        PlayerPrefs.SetInt("ammo_" + weapon, Ammo(weapon) + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void UseAmmo(Weapon weapon)
    {
        if (TestMode) return;
        PlayerPrefs.SetInt("ammo_" + weapon, Mathf.Max(0, Ammo(weapon) - 1));
        PlayerPrefs.Save();
    }

    // Tanga yetsa sotib oladi va true qaytaradi
    public static bool TryBuy(Upgrade upgrade)
    {
        int level = LevelOf(upgrade);
        int price = TestMode ? 0 : PriceOf(upgrade);
        if (!IsOpen(upgrade) || level >= MaxLevel || Coins < price) return false;

        PlayerPrefs.SetInt(CoinsKey, Coins - price);
        PlayerPrefs.SetInt("upgrade_" + upgrade, level + 1);
        PlayerPrefs.Save();
        return true;
    }
}