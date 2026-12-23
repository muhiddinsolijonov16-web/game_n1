using UnityEditor;
using UnityEngine;

/// <summary>Levellarni sinash uchun menyu: Tools > Strategiya.</summary>
public static class LevelTools
{
    [MenuItem("Tools/Strategiya/Levellar - hammasini ochish")]
    public static void UnlockAll()
    {
        LevelProgress.UnlockAll();
        Debug.Log("[LevelTools] Hamma level ochildi. Play'ni qayta bosing.");
    }

    [MenuItem("Tools/Strategiya/Levellar - boshidan boshlash")]
    public static void ResetAll()
    {
        LevelProgress.ResetAll();
        Debug.Log("[LevelTools] Faqat 1-level ochiq. Play'ni qayta bosing.");
    }
}
