using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Game.View
{
    /// <summary>Telefondagi Google hisobidan ID token oladi (faqat Android qurilmada).</summary>
    public static class GoogleAuth
    {
        // Web client ID maxfiy emas. Serverdagi qiymat bilan bir xil bo'lishi shart
        public const string WebClientId =
            "369980863099-0fbfodp5buetbaruq4da6jak77i3j0v2.apps.googleusercontent.com";

        private const int TimeoutMs = 120000;

        public struct Result
        {
            public string IdToken; // muvaffaqiyatsiz bo'lsa null
            public string Error;
        }

        public static async Task<Result> SignIn(string deviceToken)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var bridge = new AndroidJavaClass("com.uznovagames.ordenix.GoogleSignInBridge"))
                {
                    bridge.CallStatic("signIn", activity, WebClientId, Nonce(deviceToken));
                    for (int waited = 0; waited < TimeoutMs; waited += 100)
                    {
                        await Task.Delay(100);
                        int status = bridge.CallStatic<int>("status");
                        if (status == 1) return new Result { IdToken = bridge.CallStatic<string>("result") };
                        if (status == 2) return new Result { Error = "Bekor qilindi" };
                        if (status == 3)
                        {
                            string reason = bridge.CallStatic<string>("result");
                            Debug.LogWarning("[GoogleAuth] " + reason);
                            return new Result { Error = "Google xatosi: " + reason };
                        }
                    }
                    return new Result { Error = "Google javob bermadi" };
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return new Result { Error = "Google bilan kirib bo'lmadi" };
            }
#else
            await Task.Yield();
            return new Result { Error = "Google faqat telefonda ishlaydi" };
#endif
        }

        // server ham xuddi shunday hisoblaydi: token shu qurilma uchun olinganini tekshiradi
        private static string Nonce(string deviceToken)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(deviceToken));
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
