using UnityEngine;

// Qaysi level ochilganini telefonda saqlaydi
public static class LevelProgress
{
    private const string Key = "unlocked_level";

    // Eng oxirgi ochiq level (boshida 1)
    public static int Unlocked =>
        Mathf.Clamp(PlayerPrefs.GetInt(Key, 1), 1, LevelCatalog.LevelCount);

    // Level ochiqmi?
    public static bool IsUnlocked(int level) => level >= 1 && (PlayerProfile.TestMode ? level <= LevelCatalog.LevelCount : level <= Unlocked);

    // Yutganda chaqiriladi: keyingi levelni ochadi
    public static void Complete(int level)
    {
        // Eski levelni qayta yutsa, hech narsa o'zgarmaydi
        if (level != Unlocked || level >= LevelCatalog.LevelCount) return;

        PlayerPrefs.SetInt(Key, level + 1);
        PlayerPrefs.Save();
    }

    // Sinov uchun: hamma levelni ochish
    public static void UnlockAll()
    {
        PlayerPrefs.SetInt(Key, LevelCatalog.LevelCount);
        PlayerPrefs.Save();
    }

    // Sinov uchun: hammasini boshidan boshlash
    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}