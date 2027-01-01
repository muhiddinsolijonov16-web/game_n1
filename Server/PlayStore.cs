#nullable enable
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

/// <summary>
/// Google Play xaridini tekshiradi (Android Publisher API, purchases.products.get).
/// Kirish uchun "service account" JSON kaliti ishlatiladi.
/// </summary>
public sealed class PlayStore
{
    public enum State { Purchased, Pending, Invalid, Unavailable }

    private const string TokenUrl = "https://oauth2.googleapis.com/token";
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

    private readonly string _email;
    private readonly string _privateKey;
    private readonly string _package;
    private readonly ILogger _log;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _access;
    private DateTime _expires = DateTime.MinValue;

    public PlayStore(string keyJson, string package, ILogger log)
    {
        using var json = JsonDocument.Parse(keyJson);
        _email = json.RootElement.GetProperty("client_email").GetString()!;
        _privateKey = json.RootElement.GetProperty("private_key").GetString()!;
        _package = package;
        _log = log;
    }

    /// <summary>Xarid holati va buyurtma raqami.</summary>
    public async Task<(State State, string OrderId)> Check(string product, string purchaseToken)
    {
        try
        {
            string url = "https://androidpublisher.googleapis.com/androidpublisher/v3/applications/" + _package
                + "/purchases/products/" + Uri.EscapeDataString(product)
                + "/tokens/" + Uri.EscapeDataString(purchaseToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await AccessToken());
            using var response = await Http.SendAsync(request);

            // soxta yoki eskirgan kalit
            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound or HttpStatusCode.Gone)
                return (State.Invalid, "");
            if (!response.IsSuccessStatusCode)
            {
                // 401/403: odatda Play Console'da service account'ga ruxsat berilmagan
                _log.LogError("Google Play javobi: {Status}", (int)response.StatusCode);
                return (State.Unavailable, "");
            }

            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = body.RootElement;
            string order = root.TryGetProperty("orderId", out var id) ? id.GetString() ?? "" : "";
            // 0 = to'langan, 1 = bekor qilingan, 2 = kutilmoqda
            int state = root.TryGetProperty("purchaseState", out var value) ? value.GetInt32() : -1;
            return state == 0 ? (State.Purchased, order)
                : state == 2 ? (State.Pending, order)
                : (State.Invalid, order);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException
            or KeyNotFoundException or CryptographicException or ArgumentException or InvalidOperationException)
        {
            _log.LogError(e, "Google Play xaridi tekshirilmadi");
            return (State.Unavailable, "");
        }
    }

    // imzolangan JWT'ni bir soatlik kirish tokeniga almashtiradi
    private async Task<string> AccessToken()
    {
        await _lock.WaitAsync();
        try
        {
            if (_access is not null && DateTime.UtcNow < _expires) return _access;

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string header = Encode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", typ = "JWT" }));
            string claims = Encode(JsonSerializer.SerializeToUtf8Bytes(new
            {
                iss = _email,
                scope = "https://www.googleapis.com/auth/androidpublisher",
                aud = TokenUrl,
                iat = now,
                exp = now + 3600
            }));
            using var rsa = RSA.Create();
            rsa.ImportFromPem(_privateKey);
            string signature = Encode(rsa.SignData(Encoding.ASCII.GetBytes(header + "." + claims),
                HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

            using var response = await Http.PostAsync(TokenUrl, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                ["assertion"] = header + "." + claims + "." + signature
            }));
            response.EnsureSuccessStatusCode();
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            _access = body.RootElement.GetProperty("access_token").GetString()!;
            _expires = DateTime.UtcNow.AddSeconds(body.RootElement.GetProperty("expires_in").GetInt32() - 60);
            return _access;
        }
        finally { _lock.Release(); }
    }

    private static string Encode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
