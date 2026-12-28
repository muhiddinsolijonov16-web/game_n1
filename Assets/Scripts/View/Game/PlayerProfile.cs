using UnityEngine;

// O'yinchi profili: tanga va kuchaytirishlar (telefonda saqlanadi)
public static class PlayerProfile
{
    public enum Upgrade { Speed, StartHp, Tank, Rocket }
    public enum Weapon { Tank, Rocket }

    // SINOV rejimi: hammasi ochiq va bepul. Chiqarishdan oldin false qiling!
    public static readonly bool TestMode = false;

    public const int MaxLevel = 5;          // har bir kuchaytirishning eng yuqori darajasi
    public const float SpeedStep = 0.08f;   // har daraja tezlikka +8%
    public const int PriceStep = 30;        // tezlik va jon: 30, 60, 90, 120, 150
    public const int TankPriceStep = 60;    // tank: 60, 120, 180, 240, 300
    public const int RocketPriceStep = 100; // raketa: 100, 200, 300, 400, 500

    private const string CoinsKey = "coins";

    public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

    public static int LevelOf(Upgrade upgrade) =>
        Mathf.Clamp(PlayerPrefs.GetInt("upgrade_" + upgrade, 0), 0, MaxLevel);

    // Keyingi daraja narxi
    public static int PriceOf(Upgrade upgrade) => (LevelOf(upgrade) + 1) *
        (upgrade == Upgrade.Rocket ? RocketPriceStep : upgrade == Upgrade.Tank ? TankPriceStep : PriceStep);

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
        : 10 + LevelOf(Upgrade.Rocket); // oxirgi darajada 15

    // Qurol otilganda o'z qal'angizdan ayiriladigan askar
    public static int CostOf(Weapon weapon) => weapon == Weapon.Tank ? 8 : 10;

    // O'qlar bepul va cheksiz: qurol ochilgan bo'lsa bas (otganda faqat askar ketadi)
    public static bool HasAmmo(Weapon weapon) => IsOpen(weapon);

    // ------------------------------------------------------------ olmos va skinlar

    // 0-3 tekin ranglar, 4-7 tangaga, 8 (harbiy) olmosga
    public static readonly string[] SkinNames =
        { "Qizil", "Ko'k", "Yashil", "Sariq", "Binafsha", "To'q sariq", "Qora", "Oltin", "Harbiy" };
    private static readonly int[] SkinPrices = { 0, 0, 0, 0, 200, 300, 500, 800, 50 };
    public const int FreeSkins = 4;
    public const int MilitarySkin = 8;
    public const int GemsPerLevel = 5; // har bir level birinchi marta yutilganda

    public static int Gems => PlayerPrefs.GetInt("gems", 0);

    public static void AwardGems(int level)
    {
        string key = "gem_level_" + level;
        if (PlayerPrefs.GetInt(key, 0) == 1) return;

        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.SetInt("gems", Gems + GemsPerLevel);
        PlayerPrefs.Save();
    }

    public static int SkinPrice(int skin) => SkinPrices[skin];
    public static bool IsBought(int skin) => skin < FreeSkins || PlayerPrefs.GetInt("skin_" + skin, 0) == 1;
    // sinov rejimida sotib olinmagan skinni ham kiyib ko'rsa bo'ladi
    public static bool CanWear(int skin) => TestMode || IsBought(skin);

    public static int Skin
    {
        get
        {
            int skin = Mathf.Clamp(PlayerPrefs.GetInt("skin", 0), 0, SkinNames.Length - 1);
            return CanWear(skin) ? skin : 0;
        }
    }

    // Tanlaydi; sotib olinmagan bo'lsa (va yetsa) sotib oladi
    public static bool TryWear(int skin)
    {
        if (!CanWear(skin))
        {
            bool gems = skin == MilitarySkin;
            int balance = gems ? Gems : Coins;
            if (balance < SkinPrices[skin]) return false;

            PlayerPrefs.SetInt(gems ? "gems" : CoinsKey, balance - SkinPrices[skin]);
            PlayerPrefs.SetInt("skin_" + skin, 1);
        }

        PlayerPrefs.SetInt("skin", skin);
        PlayerPrefs.Save();
        return true;
    }

    // Match boshlanganda eslab qolinadi: o'yin o'rtasida rang aralashib ketmaydi
    private static int matchSkin = -1;
    public static void LockSkinForMatch() => matchSkin = Skin;

    // Shu telefondagi o'yinchi raqami (offline'da 0, online'da server beradi)
    public static int LocalPlayer = 0;

    // Egasi (0 = o'yinchi, 1-3 = botlar) qaysi rangda chiziladi
    public static int ColorIndexOf(int owner)
    {
        if (owner < 0 || owner > 3) return owner;
        if (matchSkin < 0) matchSkin = Skin;
        // online'da 1-o'yinchi bo'lsangiz ham o'z skiningiz sizda ko'rinadi
        if (owner == LocalPlayer) return matchSkin;
        if (owner == 0) owner = LocalPlayer;

        // bot o'yinchining rangiga (yoki juda o'xshashiga) tushsa, u qizil bo'ladi
        bool same = owner == matchSkin
            || (owner == 3 && (matchSkin == 5 || matchSkin == 7))
            || (owner == 2 && matchSkin == MilitarySkin);
        return same ? 0 : owner;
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