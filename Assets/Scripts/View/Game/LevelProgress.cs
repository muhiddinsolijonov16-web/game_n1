using UnityEngine;

// Qaysi level ochilganini telefonda saqlaydi
public static class LevelProgress
{
    private const string Key = "unlocked_level";

    // Navbatdagi level (boshida 1). Hisob tiklanganda serverdagi mukofotlangan leveldan davom etadi
    public static int Unlocked =>
        Mathf.Max(1, PlayerPrefs.GetInt(Key, 1), PlayerProfile.Server.RewardLevel + 1);

    // Yutganda chaqiriladi: keyingi levelni ochadi
    public static void Complete(int level)
    {
        // Eski levelni qayta yutsa, hech narsa o'zgarmaydi
        if (level != Unlocked) return;

        PlayerPrefs.SetInt(Key, level + 1);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------ yulduzlar

    private const string StarsKey = "level_stars"; // har level uchun bitta raqam: 0-3

    /// <summary>Levelda olingan eng yaxshi yulduz soni (0-3).</summary>
    public static int Stars(int level)
    {
        if (level < 1) return 0;
        string saved = PlayerPrefs.GetString(StarsKey, string.Empty);
        int stars = level <= saved.Length ? Mathf.Clamp(saved[level - 1] - '0', 0, 3) : 0;
        // yulduzlar qo'shilishidan oldin yutilgan levellar kamida 1 yulduzli
        return stars == 0 && level < PlayerPrefs.GetInt(Key, 1) ? 1 : stars;
    }

    public static void SetStars(int level, int stars)
    {
        if (level < 1 || stars <= Stars(level)) return;
        char[] saved = PlayerPrefs.GetString(StarsKey, string.Empty)
            .PadRight(level, '0').ToCharArray();
        saved[level - 1] = (char)('0' + Mathf.Clamp(stars, 0, 3));
        PlayerPrefs.SetString(StarsKey, new string(saved));
        PlayerPrefs.Save();
    }

    public static int TotalStars
    {
        get
        {
            int sum = 0;
            for (int i = 1; i <= Unlocked; i++) sum += Stars(i);
            return sum;
        }
    }

    // Sinov uchun: 100-levelga o'tish
    public static void UnlockAll()
    {
        PlayerPrefs.SetInt(Key, LevelCatalog.MaxDifficultyLevel);
        PlayerPrefs.Save();
    }

    // Sinov uchun: hammasini boshidan boshlash
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.DeleteKey(StarsKey);
        PlayerPrefs.Save();
    }
}