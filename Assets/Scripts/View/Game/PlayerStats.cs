using Game.Core;
using UnityEngine;

namespace Game.View
{
    /// <summary>Telefondagi statistika, tajriba (XP), avatar va kunlik vazifa hisobi.</summary>
    public static class PlayerStats
    {
        public const int AvatarCount = 3;

        private const string GamesKey = "stat_games";
        private const string WinsKey = "stat_wins";
        private const string SecondsKey = "stat_seconds";
        private const string SentKey = "stat_sent";
        private const string XpKey = "stat_xp";
        private const string AvatarKey = "avatar";
        private const string DayKey = "quest_day";
        private const string DayGamesKey = "quest_games";
        private const string DaySecondsKey = "quest_seconds";
        private const string DayWinsKey = "quest_wins";
        private const string DayOnlineKey = "quest_online";

        private static float unsaved; // hali yozilmagan soniyalar

        public static int Games => PlayerPrefs.GetInt(GamesKey, 0);
        public static int Wins => PlayerPrefs.GetInt(WinsKey, 0);
        public static int Seconds => PlayerPrefs.GetInt(SecondsKey, 0);
        public static int SoldiersSent => PlayerPrefs.GetInt(SentKey, 0);
        public static int Xp => PlayerPrefs.GetInt(XpKey, 0);

        public static int Avatar
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(AvatarKey, 0), 0, AvatarCount - 1);
            set { PlayerPrefs.SetInt(AvatarKey, value % AvatarCount); PlayerPrefs.Save(); }
        }

        // ------------------------------------------------------------ daraja

        /// <summary>n-darajadan keyingisiga 100*n tajriba kerak.</summary>
        public static void LevelInfo(out int level, out int current, out int need)
        {
            level = 1;
            current = Xp;
            while (current >= level * 100 && level < 99)
            {
                current -= level * 100;
                level++;
            }
            need = level * 100;
        }

        public static int Level
        {
            get { LevelInfo(out int level, out _, out _); return level; }
        }

        public static string RankName
        {
            get
            {
                int level = Level;
                return level < 3 ? "Yangi boshlovchi" : level < 6 ? "Askar" : level < 10 ? "Serjant"
                    : level < 15 ? "Leytenant" : level < 20 ? "Kapitan" : level < 28 ? "Mayor"
                    : level < 40 ? "Polkovnik" : "General";
            }
        }

        // ------------------------------------------------------------ yozish

        public static void RecordMatch(bool won, bool online, int soldiersSent)
        {
            NewDay();
            Add(GamesKey, 1);
            Add(DayGamesKey, 1);
            Add(SentKey, soldiersSent);
            Add(XpKey, won ? 30 : 10);
            if (won)
            {
                Add(WinsKey, 1);
                Add(DayWinsKey, 1);
            }
            if (online) Add(DayOnlineKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Jang paytida har kadrda chaqiriladi.</summary>
        public static void AddPlayTime(float seconds)
        {
            unsaved += seconds;
            if (unsaved < 1f) return;

            int whole = (int)unsaved;
            unsaved -= whole;
            NewDay();
            Add(SecondsKey, whole);
            Add(DaySecondsKey, whole);
        }

        // ------------------------------------------------------------ kunlik vazifa

        public static int QuestProgress(int quest)
        {
            NewDay();
            int value = quest == Economy.QuestPlay ? PlayerPrefs.GetInt(DayGamesKey, 0)
                : quest == Economy.QuestMinutes ? PlayerPrefs.GetInt(DaySecondsKey, 0) / 60
                : quest == Economy.QuestWin ? PlayerPrefs.GetInt(DayWinsKey, 0)
                : PlayerPrefs.GetInt(DayOnlineKey, 0);
            return Mathf.Min(value, Economy.QuestTargets[quest]);
        }

        public static bool QuestDone(int quest) => QuestProgress(quest) >= Economy.QuestTargets[quest];

        private static void NewDay()
        {
            int today = Economy.DayOf(System.DateTime.UtcNow);
            if (PlayerPrefs.GetInt(DayKey, 0) == today) return;

            PlayerPrefs.SetInt(DayKey, today);
            PlayerPrefs.DeleteKey(DayGamesKey);
            PlayerPrefs.DeleteKey(DaySecondsKey);
            PlayerPrefs.DeleteKey(DayWinsKey);
            PlayerPrefs.DeleteKey(DayOnlineKey);
        }

        // ------------------------------------------------------------ tozalash

        /// <summary>Faqat statistika: tanga, yulduz, daraja va reytingga tegilmaydi.</summary>
        public static void ResetStatistics()
        {
            PlayerPrefs.DeleteKey(GamesKey);
            PlayerPrefs.DeleteKey(WinsKey);
            PlayerPrefs.DeleteKey(SecondsKey);
            PlayerPrefs.DeleteKey(SentKey);
            PlayerPrefs.Save();
        }

        /// <summary>Hisob almashganda yoki o'chirilganda.</summary>
        public static void ForgetAll()
        {
            ResetStatistics();
            PlayerPrefs.DeleteKey(XpKey);
            PlayerPrefs.DeleteKey(AvatarKey);
            PlayerPrefs.DeleteKey(DayKey);
            PlayerPrefs.DeleteKey(DayGamesKey);
            PlayerPrefs.DeleteKey(DaySecondsKey);
            PlayerPrefs.DeleteKey(DayWinsKey);
            PlayerPrefs.DeleteKey(DayOnlineKey);
        }

        private static void Add(string key, int value) => PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + value);

        // ------------------------------------------------------------ ulashish

        /// <summary>Telefonda "Ulashish" oynasini ochadi. Kompyuterda matn nusxalanadi (true).</summary>
        public static bool Share(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    intent.Call<AndroidJavaObject>("setType", "text/plain").Dispose();
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text).Dispose();
                    activity.Call("startActivity", intent);
                }
                return false;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
#endif
            GUIUtility.systemCopyBuffer = text;
            return true;
        }
    }
}
