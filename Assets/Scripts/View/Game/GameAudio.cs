using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Butun o'yin ovozi shu yerda: musiqa, effektlar va titrash.
    /// Sahnaga hech narsa qo'yish shart emas, birinchi chaqiruvda o'zi yaratiladi.
    /// Ovoz fayllari: Assets/Resources/Audio
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const string MusicKey = "music_volume";
        private const string SfxKey = "sfx_volume";
        private const string VibrationKey = "vibration";
        private const float MusicScale = 0.6f; // musiqa effektlarni bosib ketmasin

        private static GameAudio instance;

        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private AudioSource music;
        private AudioSource effects;

        private static GameAudio Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("GameAudio");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<GameAudio>();
                    instance.Init();
                }

                return instance;
            }
        }

        private void Init()
        {
            // sahnada "quloq" bo'lmasa, hech qanday ovoz eshitilmaydi
            if (FindFirstObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }

            AudioListener.volume = 1f;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            music.volume = MusicVolume * MusicScale;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
        }

        // ------------------------------------------------------------ sozlamalar

        // eski "Ovoz o'chirilgan" tanlovi saqlanib qoladi
        private static float DefaultVolume { get { return PlayerPrefs.GetInt("sound", 1); } }

        public static float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(MusicKey, DefaultVolume * 0.7f); }
            set
            {
                PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value));
                Instance.music.volume = Mathf.Clamp01(value) * MusicScale;
            }
        }

        public static float SfxVolume
        {
            get { return PlayerPrefs.GetFloat(SfxKey, DefaultVolume); }
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); }
        }

        public static bool Vibration
        {
            get { return PlayerPrefs.GetInt(VibrationKey, 1) == 1; }
            set { PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0); }
        }

        // ------------------------------------------------------------ musiqa

        public static void MenuMusic() { Instance.PlayMusic("music_menu"); }
        public static void BattleMusic() { StopMusic(); } // jangda faqat effektlar
        public static void StopMusic() { Instance.music.Stop(); }

        private void PlayMusic(string name)
        {
            AudioClip clip = Load(name);
            if (clip == null || (music.clip == clip && music.isPlaying)) return;

            music.clip = clip;
            music.Play();
        }

        // ------------------------------------------------------------ effektlar

        /// <summary>Nomi bo'yicha effekt: click, send, tank, rocket, explosion, coin, upgrade, win, firework.</summary>
        public static void Play(string name)
        {
            GameAudio a = Instance;
            AudioClip clip = a.Load(name);
            if (clip == null) return;

            // bir xil ovoz ustma-ust tushib, shovqin bo'lmasin
            float last;
            if (a.lastPlayed.TryGetValue(name, out last) && Time.unscaledTime - last < 0.08f) return;
            a.lastPlayed[name] = Time.unscaledTime;

            a.effects.PlayOneShot(clip, SfxVolume);
        }

        public static void Click() { Play("click"); }

        private AudioClip Load(string name)
        {
            AudioClip clip;
            if (!clips.TryGetValue(name, out clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                if (clip == null) Debug.LogWarning("[GameAudio] Ovoz topilmadi: " + name);
                clips[name] = clip;
            }

            return clip;
        }

        // ------------------------------------------------------------ titrash

        public static void Vibrate(int milliseconds)
        {
            if (!Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    vibrator.Call("vibrate", (long)milliseconds);
                }
            }
            catch (System.Exception)
            {
                // Handheld.Vibrate yozilgani uchun Unity VIBRATE ruxsatini o'zi qo'shadi
                Handheld.Vibrate();
            }
#endif
        }
    }
}