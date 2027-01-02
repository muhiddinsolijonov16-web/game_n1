using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Game.Core;
using Game.View;
using UnityEngine;

// O'yinchi profili. Haqiqiy qiymatlar serverda; telefonda oxirgi nusxasi saqlanadi (offline o'yin uchun).
public static class PlayerProfile
{
    public enum Upgrade { Speed, StartHp, Tank, Rocket, Capacity }
    public enum Weapon { Tank, Rocket }

    // SINOV rejimi: hammasi ochiq (xarid baribir serverda). Chiqarishdan oldin false qiling!
    public static readonly bool TestMode = false;

    public const int MaxLevel = Economy.MaxLevel;
    public const float SpeedStep = Economy.SpeedStep;

    // eski "coins", "gems", "upgrade_*" kalitlari ataylab o'qilmaydi (ko'chirilmaydi)
    private const string CacheKey = "srv_profile";
    private const string PendingKey = "srv_pending"; // yuborilmagan mukofotlar: "raqam:level,..."
    private const string SeqKey = "srv_seq";
    private const string SkinKey = "srv_skin";
    private const string WonKey = "won_levels"; // eski yozuv (bit-niqob), faqat o'qiladi
    private const string WonLevelKey = "won_level"; // mukofoti olingan eng katta level
    private const int MaxPending = 100;

    private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);

    private static ProfileState Cached =>
        ProfileState.Parse(PlayerPrefs.GetString(CacheKey, string.Empty)) ?? new ProfileState();

    // serverga hali yetmagan mukofotlar ham qo'shib ko'rsatiladi
    public static int Coins
    {
        get
        {
            int coins = Cached.Coins;
            foreach (var win in Pending()) coins += Economy.LevelReward(win.Level);
            return coins;
        }
    }

    public static int LevelOf(Upgrade upgrade) => Mathf.Clamp(Cached.Levels[(int)upgrade], 0, Economy.MaxOf((int)upgrade));

    // Keyingi daraja narxi
    public static int PriceOf(Upgrade upgrade) => Economy.PriceOf((int)upgrade, LevelOf(upgrade));

    public static float SpeedMultiplier => 1f + LevelOf(Upgrade.Speed) * SpeedStep;
    public static int BonusHp => LevelOf(Upgrade.StartHp);
    public static int CapacityBonus => LevelOf(Upgrade.Capacity) * Economy.CapacityStep;

    // Yutganda beriladigan tanga
    public static int RewardFor(int level) => Economy.LevelReward(level);

    // Oxirgi offline g'alabada berilgan tanga (level avval yutilgan bo'lsa 0)
    public static int LastWinReward { get; private set; }

    // Offline level yutildi. Tanga faqat birinchi marta: navbatga yoziladi va serverga yuboriladi
    public static void RecordWin(int level)
    {
        int won = Mathf.Max(PlayerPrefs.GetInt(WonLevelKey, 0), Cached.RewardLevel);
        // eski bit-niqobdagi eng katta level
        for (int old = PlayerPrefs.GetInt(WonKey, 0), i = 1; old != 0; old >>= 1, i++)
            if ((old & 1) != 0) won = Mathf.Max(won, i);
        if (level <= won)
        {
            LastWinReward = 0;
            return;
        }
        PlayerPrefs.SetInt(WonLevelKey, level);
        LastWinReward = RewardFor(level);

        var pending = Pending();
        long seq = System.Math.Max(long.Parse(PlayerPrefs.GetString(SeqKey, "0")), Cached.LastClaim) + 1;
        if (pending.Count < MaxPending) pending.Add((seq, level));
        PlayerPrefs.SetString(SeqKey, seq.ToString());
        SavePending(pending);
        _ = Sync();
    }

    // ------------------------------------------------------------ ism, vazifa va almashtirish

    private const string NameKey = "pending_name"; // serverga hali yuborilmagan ism

    public static ProfileState Server => Cached;

    /// <summary>Ekranda ko'rinadigan ism.</summary>
    public static string DisplayName
    {
        get
        {
            string pending = PlayerPrefs.GetString(NameKey, string.Empty);
            if (pending.Length > 0) return pending;
            string name = Cached.Name;
            return string.IsNullOrEmpty(name) ? "Askar" : name;
        }
    }

    public static bool IsValidName(string name) =>
        name != null && name.Length >= 3 && name.Length <= 16
        && System.Linq.Enumerable.All(name, c => char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '\'' || c == '’');

    // Ismni o'zgartiradi. Internet bo'lmasa, keyin yuboriladi. Xato bo'lsa sababini qaytaradi
    public static async Task<string> Rename(string name)
    {
        name = (name ?? string.Empty).Trim();
        if (!IsValidName(name)) return "Ism 3-16 ta belgi bo'lsin";

        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.Rename(GameSession.ServerUrl, GameSession.Token, name);
            if (reply.Status == 400) return "Bu ism mumkin emas";
            if (reply.State == null) PlayerPrefs.SetString(NameKey, name);
            else PlayerPrefs.DeleteKey(NameKey);
            Store(reply.State);
            PlayerPrefs.Save();
            return reply.State != null ? null : "Ism saqlandi, internet bo'lganda yuboriladi";
        }
        finally { Gate.Release(); }
    }

    /// <summary>Bugun shu vazifaning mukofoti olinganmi.</summary>
    public static bool QuestClaimed(int quest)
    {
        ProfileState state = Cached;
        return state.QuestDay == Economy.DayOf(System.DateTime.UtcNow) && (state.QuestMask & (1 << quest)) != 0;
    }

    public static async Task<string> ClaimQuest(int quest)
    {
        if (!await Sync()) return "Internet yo'q yoki server o'chiq";

        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.ClaimQuest(GameSession.ServerUrl, GameSession.Token, quest);
            Store(reply.State);
            return reply.State != null ? null : "Mukofotni hozir olib bo'lmaydi";
        }
        finally { Gate.Release(); }
    }

    public static async Task<string> Exchange(int offer)
    {
        if (!await Sync()) return "Internet yo'q yoki server o'chiq";

        await Gate.WaitAsync();
        try
        {
            ProfileState now = Cached;
            if (now.Coins + Economy.ExchangeCoins[offer] < 0) return "Tanga yetarli emas";
            if (now.Gems + Economy.ExchangeGems[offer] < 0) return "Olmos yetarli emas";
            ProfileReply reply = await ProfileApi.Exchange(
                GameSession.ServerUrl, GameSession.Token, offer, now.Coins, now.Gems);
            Store(reply.State);
            return reply.State != null ? null : "Xarid amalga oshmadi";
        }
        finally { Gate.Release(); }
    }

    /// <summary>Pulga olingan olmosni server tekshirib hisobga qo'shadi. HTTP holat kodini qaytaradi.</summary>
    public static async Task<int> RedeemPurchase(string product, string purchaseToken)
    {
        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.BuyGems(
                GameSession.ServerUrl, GameSession.Token, product, purchaseToken);
            Store(reply.State);
            // 200 bo'lib, javob buzuq kelsa: tasdiqlamaymiz, keyin qayta so'raymiz
            return reply.Status == 200 && reply.State == null ? 0 : reply.Status;
        }
        finally { Gate.Release(); }
    }

    // Navbatdagi mukofotlarni yuboradi va profilni oladi. false = serverga ulanib bo'lmadi
    public static async Task<bool> Sync()
    {
        await Gate.WaitAsync();
        try
        {
            while (Pending().Count > 0)
            {
                var win = Pending()[0];
                ProfileReply reply = await ProfileApi.Reward(GameSession.ServerUrl, GameSession.Token, win.Level, win.Seq);
                if (reply.State == null && reply.Status != 400) break; // keyinroq qayta urinadi

                // 400: buzuq yozuv, tashlab yuboriladi
                var pending = Pending();
                pending.RemoveAll(p => p.Seq == win.Seq);
                SavePending(pending);
                Store(reply.State);
            }

            ProfileState state = await ProfileApi.Load(GameSession.ServerUrl, GameSession.Token);
            Store(state);

            string pendingName = PlayerPrefs.GetString(NameKey, string.Empty);
            if (state != null && pendingName.Length > 0)
            {
                ProfileReply renamed = await ProfileApi.Rename(GameSession.ServerUrl, GameSession.Token, pendingName);
                // 400: ism rad etildi, qayta yuborilmaydi
                if (renamed.State != null || renamed.Status == 400) PlayerPrefs.DeleteKey(NameKey);
                Store(renamed.State);
            }
            return state != null;
        }
        finally { Gate.Release(); }
    }

    // Xato bo'lsa sababini qaytaradi, muvaffaqiyatda null
    public static async Task<string> Buy(Upgrade upgrade)
    {
        if (!await Sync()) return "Internet yo'q yoki server o'chiq";

        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.BuyUpgrade(
                GameSession.ServerUrl, GameSession.Token, (int)upgrade, LevelOf(upgrade));
            Store(reply.State);
            return reply.State != null ? null : reply.Status == 409 ? "Tanga yetarli emas" : "Xarid amalga oshmadi";
        }
        finally { Gate.Release(); }
    }

    // Skinni sotib oladi va kiyadi. Xato bo'lsa sababini qaytaradi
    public static async Task<string> BuySkin(int skin)
    {
        if (!await Sync()) return "Internet yo'q yoki server o'chiq";

        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.BuySkin(GameSession.ServerUrl, GameSession.Token, skin);
            Store(reply.State);
            if (reply.State != null)
            {
                TryWear(skin);
                return null;
            }
            if (reply.Status != 409) return "Xarid amalga oshmadi";
            return skin == MilitarySkin ? "Olmos yetarli emas" : "Tanga yetarli emas";
        }
        finally { Gate.Release(); }
    }

    // Tiklash kodi: parol kabi, boshqalarga berilmaydi
    public static string RecoveryCode => GameSession.Token;

    // Koddagi hisobga o'tadi. Xato bo'lsa sababini qaytaradi, muvaffaqiyatda null
    public static async Task<string> Restore(string code)
    {
        code = (code ?? string.Empty).Trim().ToLowerInvariant();
        if (code.Length != 32 || !System.Linq.Enumerable.All(code, System.Uri.IsHexDigit))
            return "Kod noto'g'ri";
        if (code == GameSession.Token) return "Bu hozirgi hisobingiz";

        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.Find(GameSession.ServerUrl, code);
            if (reply.State == null)
                return reply.Status == 404 ? "Bunday hisob topilmadi" : "Serverga ulanib bo'lmadi";

            PlayerPrefs.SetString("player_token", code);
            ForgetLocal();
            Store(reply.State);
            return null;
        }
        finally { Gate.Release(); }
    }

    private static string googleIdToken; // tasdiq kutayotgan token

    /// <summary>Google boshqa hisobga ulangan: SwitchToGoogle bilan o'tish mumkin.</summary>
    public const string GoogleHasOtherAccount = "other";

    // Google bilan kiradi. Muvaffaqiyatda null
    public static async Task<string> SignInWithGoogle()
    {
        GoogleAuth.Result auth = await GoogleAuth.SignIn(GameSession.Token);
        if (auth.IdToken == null) return auth.Error;
        googleIdToken = auth.IdToken;
        // offline mukofotlar avval hozirgi hisobga yoziladi
        await Sync();
        return await SendGoogle(false);
    }

    // Google'ga ulangan hisobga o'tadi
    public static Task<string> SwitchToGoogle() => SendGoogle(true);

    private static async Task<string> SendGoogle(bool switchAccount)
    {
        if (googleIdToken == null) return "Qaytadan kiring";
        await Gate.WaitAsync();
        try
        {
            ProfileReply reply = await ProfileApi.LinkGoogle(
                GameSession.ServerUrl, GameSession.Token, googleIdToken, switchAccount);
            if (reply.Status == 409) return GoogleHasOtherAccount;
            googleIdToken = null;
            if (reply.Status == 403) return "Bu hisobga boshqa Google ulangan";
            if (reply.Status == 401) return "Google tasdiqlanmadi";
            if (reply.State == null) return "Serverga ulanib bo'lmadi";
            if (switchAccount) ForgetLocal();
            Store(reply.State);
            return null;
        }
        finally { Gate.Release(); }
    }

    // Serverdagi hisobni o'chiradi va toza mehmon hisobidan boshlaydi
    public static async Task<string> DeleteAccount()
    {
        await Gate.WaitAsync();
        try
        {
            int status = await ProfileApi.DeleteAccount(GameSession.ServerUrl, GameSession.Token);
            if (status != 200) return "O'chirib bo'lmadi, keyinroq urinib ko'ring";
            PlayerPrefs.DeleteKey("player_token");
            PlayerPrefs.DeleteKey(CacheKey);
            ForgetLocal();
            PlayerPrefs.Save();
            return null;
        }
        finally { Gate.Release(); }
    }

    // eski hisobning mahalliy ma'lumotlari yangisiga o'tmasin
    private static void ForgetLocal()
    {
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.DeleteKey(SeqKey);
        PlayerPrefs.DeleteKey(WonKey);
        PlayerPrefs.DeleteKey(WonLevelKey);
        PlayerPrefs.DeleteKey(SkinKey);
        PlayerPrefs.DeleteKey(NameKey);
        PlayerStats.ForgetAll();
    }

    private static void Store(ProfileState state)
    {
        if (state == null) return;
        PlayerPrefs.SetString(CacheKey, state.ToText());
        PlayerPrefs.Save();
    }

    private static List<(long Seq, int Level)> Pending()
    {
        var list = new List<(long Seq, int Level)>();
        foreach (string item in PlayerPrefs.GetString(PendingKey, string.Empty).Split(','))
        {
            string[] parts = item.Split(':');
            if (parts.Length == 2 && long.TryParse(parts[0], out long seq) && int.TryParse(parts[1], out int level))
                list.Add((seq, level));
        }
        return list;
    }

    private static void SavePending(List<(long Seq, int Level)> list)
    {
        PlayerPrefs.SetString(PendingKey, string.Join(",", list.ConvertAll(p => p.Seq + ":" + p.Level)));
        PlayerPrefs.Save();
    }

    // Tank va raketa tangaga sotib olingach ochiladi
    public static bool IsOpen(Upgrade upgrade) => TestMode || Economy.IsUnlocked((int)upgrade, Cached.Levels);

    public static bool IsOpen(Weapon weapon) =>
        IsOpen(weapon == Weapon.Tank ? Upgrade.Tank : Upgrade.Rocket);

    public static int DamageOf(Weapon weapon) => weapon == Weapon.Tank
        ? Economy.BaseDamage + LevelOf(Upgrade.Tank)
        : Economy.BaseDamage + LevelOf(Upgrade.Rocket); // 5-darajada 15

    // Qurol otilganda o'z qal'angizdan ayiriladigan askar
    public static int CostOf(Weapon weapon) => weapon == Weapon.Tank ? 8 : 10;

    // O'qlar bepul va cheksiz: qurol ochilgan bo'lsa bas (otganda faqat askar ketadi)
    public static bool HasAmmo(Weapon weapon) => IsOpen(weapon);

    // ------------------------------------------------------------ olmos va skinlar

 // 0-3 tekin ranglar, 4-7 tangaga, 8 (harbiy) olmosga
    public static readonly string[] SkinNames =
        { "Qizil", "Ko'k", "Yashil", "Sariq", "Binafsha", "To'q sariq", "Qora", "Oltin", "Harbiy" };
    public const int FreeSkins = Economy.FreeSkins;
    public const int MilitarySkin = Economy.MilitarySkin;

    public static int Gems => Cached.Gems;

    public static int SkinPrice(int skin) => Economy.SkinPrices[skin];
    public static bool IsBought(int skin) => skin < FreeSkins || Cached.Owns(skin);
    // sinov rejimida sotib olinmagan skinni ham kiyib ko'rsa bo'ladi
    public static bool CanWear(int skin) => TestMode || IsBought(skin);

    public static int Skin
    {
        get
        {
            int skin = Mathf.Clamp(PlayerPrefs.GetInt(SkinKey, 0), 0, SkinNames.Length - 1);
            return CanWear(skin) ? skin : 0;
        }
    }

    // Sotib olingan skinni kiyadi (internetsiz ham)
    public static bool TryWear(int skin)
    {
        if (!CanWear(skin)) return false;
        PlayerPrefs.SetInt(SkinKey, skin);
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
}
