using System;
using System.Net.Http;
using System.Threading.Tasks;
using Game.Core;

namespace Game.View
{
    /// <summary>Server javobi. Status 0 = serverga ulanib bo'lmadi.</summary>
    public struct ProfileReply
    {
        public int Status;
        public ProfileState State;
    }

    /// <summary>Profil bilan bog'liq so'rovlar.</summary>
    public static class ProfileApi
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };

        public static async Task<ProfileState> Load(string socketUrl, string token)
        {
            return (await Send(HttpMethod.Get, BaseUrl(socketUrl) + "/me", token)).State;
        }

        /// <summary>Faqat bor hisobni oladi (404 = bunday kod yo'q).</summary>
        public static Task<ProfileReply> Find(string socketUrl, string token)
        {
            return Send(HttpMethod.Get, BaseUrl(socketUrl) + "/me?existing=1", token);
        }

        /// <summary>409 = Google boshqa hisobda; 403 = bu hisobda boshqa Google bor.</summary>
        public static Task<ProfileReply> LinkGoogle(string socketUrl, string token, string idToken, bool switchAccount)
        {
            string url = BaseUrl(socketUrl) + "/me/google" + (switchAccount ? "?switch=1" : "");
            return Send(HttpMethod.Post, url, token, idToken);
        }

        public static async Task<int> DeleteAccount(string socketUrl, string token)
        {
            return (await Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/delete", token)).Status;
        }

        public static Task<ProfileReply> Rename(string socketUrl, string token, string name)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/name?name=" + Uri.EscapeDataString(name), token);
        }

        /// <summary>Liderlar jadvali matni; ulanib bo'lmasa null.</summary>
        public static Task<string> Leaderboard(string socketUrl, string token)
        {
            return GetText(BaseUrl(socketUrl) + "/leaderboard", token);
        }

        /// <summary>Do'stlar ro'yxati matni; ulanib bo'lmasa null.</summary>
        public static Task<string> Friends(string socketUrl, string token)
        {
            return GetText(BaseUrl(socketUrl) + "/friends", token);
        }

        /// <summary>action: "add" yoki "remove". Status kodini qaytaradi (0 = ulanib bo'lmadi).</summary>
        public static async Task<int> ChangeFriend(string socketUrl, string token, string action, long id)
        {
            return (await Send(HttpMethod.Post, BaseUrl(socketUrl) + "/friends/" + action + "?id=" + id, token)).Status;
        }

        private static async Task<string> GetText(string url, string token)
        {
            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    request.Headers.Add("X-Token", token);
                    using (HttpResponseMessage response = await Http.SendAsync(request))
                        return response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync() : null;
                }
            }
            catch (Exception) { return null; }
        }

        public static Task<ProfileReply> Reward(string socketUrl, string token, int level, long seq)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/reward?level=" + level + "&seq=" + seq, token);
        }

        public static Task<ProfileReply> BuyUpgrade(string socketUrl, string token, int id, int level)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/upgrade?id=" + id + "&level=" + level, token);
        }

        public static Task<ProfileReply> BuySkin(string socketUrl, string token, int id)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/skin?id=" + id, token);
        }

        /// <summary>Kunlik vazifa mukofotini oladi. 409 = olib bo'lingan yoki shart bajarilmagan.</summary>
        public static Task<ProfileReply> ClaimQuest(string socketUrl, string token, int quest)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/quest?id=" + quest, token);
        }

        /// <summary>Tanga va olmosni almashtiradi. 409 = mablag' yetarli emas yoki balans eskirgan.</summary>
        public static Task<ProfileReply> Exchange(string socketUrl, string token, int offer, int coins, int gems)
        {
            return Send(HttpMethod.Post,
                BaseUrl(socketUrl) + "/me/exchange?id=" + offer + "&coins=" + coins + "&gems=" + gems, token);
        }

        /// <summary>
        /// Google Play xaridini serverga tekshirtiradi. 200 = olmos hisobda, 202 = to'lov kutilmoqda,
        /// 409 = xarid haqiqiy emas, 0/503 = hozir tekshirib bo'lmadi.
        /// </summary>
        public static Task<ProfileReply> BuyGems(string socketUrl, string token, string product, string purchaseToken)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/purchase?product=" + Uri.EscapeDataString(product),
                token, null, purchaseToken);
        }

        /// <summary>Serverdagi veb-sahifa manzili, masalan /privacy.</summary>
        public static string PageUrl(string socketUrl, string path) => BaseUrl(socketUrl) + path;

        // ws://host:5000/ws -> http://host:5000
        private static string BaseUrl(string socketUrl)
        {
            var uri = new Uri(socketUrl);
            return (uri.Scheme == "wss" ? "https://" : "http://") + uri.Authority;
        }

        private static async Task<ProfileReply> Send(HttpMethod method, string url, string token,
            string googleToken = null, string purchaseToken = null)
        {
            try
            {
                using (var request = new HttpRequestMessage(method, url))
                {
                    request.Headers.Add("X-Token", token);
                    if (googleToken != null) request.Headers.Add("X-Google-Token", googleToken);
                    if (purchaseToken != null) request.Headers.Add("X-Purchase-Token", purchaseToken);
                    using (HttpResponseMessage response = await Http.SendAsync(request))
                    {
                        var reply = new ProfileReply { Status = (int)response.StatusCode };
                        if (response.IsSuccessStatusCode)
                            reply.State = ProfileState.Parse(await response.Content.ReadAsStringAsync());
                        return reply;
                    }
                }
            }
            catch (Exception) { return new ProfileReply(); }
        }
    }
}
