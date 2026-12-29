using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace Game.View
{
    /// <summary>Serverdagi profil.</summary>
    public sealed class ProfileData
    {
        public long Id;
        public string Name;
        public int Games;
        public int Wins;
    }

    /// <summary>Profilni o'qish va ismni o'zgartirish. Xato bo'lsa null qaytaradi.</summary>
    public static class ProfileApi
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };

        public static Task<ProfileData> Load(string socketUrl, string token)
        {
            return Send(HttpMethod.Get, BaseUrl(socketUrl) + "/me", token);
        }

        public static Task<ProfileData> Rename(string socketUrl, string token, string name)
        {
            return Send(HttpMethod.Post, BaseUrl(socketUrl) + "/me/name?name=" + Uri.EscapeDataString(name), token);
        }

        // ws://host:5000/ws -> http://host:5000
        private static string BaseUrl(string socketUrl)
        {
            var uri = new Uri(socketUrl);
            return (uri.Scheme == "wss" ? "https://" : "http://") + uri.Authority;
        }

        private static async Task<ProfileData> Send(HttpMethod method, string url, string token)
        {
            try
            {
                using (var request = new HttpRequestMessage(method, url))
                {
                    request.Headers.Add("X-Token", token);
                    using (HttpResponseMessage response = await Http.SendAsync(request))
                    {
                        if (!response.IsSuccessStatusCode) return null;
                        string[] lines = (await response.Content.ReadAsStringAsync()).Split('\n');
                        return new ProfileData
                        {
                            Id = long.Parse(lines[0]),
                            Name = lines[1],
                            Games = int.Parse(lines[2]),
                            Wins = int.Parse(lines[3])
                        };
                    }
                }
            }
            catch (Exception) { return null; }
        }
    }
}
