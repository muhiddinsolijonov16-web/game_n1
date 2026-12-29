#nullable enable
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

/// <summary>Google ID tokenini tekshiradi: imzo, kimga berilgani, muddati va nonce.</summary>
public sealed class GoogleToken(string clientId, Func<Task<string>>? keySource = null)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };
    private readonly Func<Task<string>> _keySource =
        keySource ?? (() => Http.GetStringAsync("https://www.googleapis.com/oauth2/v3/certs"));
    private readonly SemaphoreSlim _lock = new(1, 1);
    private Dictionary<string, RSAParameters> _keys = new();
    private DateTime _loaded = DateTime.MinValue;

    /// <summary>Token haqiqiy bo'lsa Google hisobining o'zgarmas ID si, aks holda null.</summary>
    public async Task<string?> Verify(string token, string nonce)
    {
        try
        {
            string[] parts = token.Split('.');
            if (parts.Length != 3) return null;
            using var header = JsonDocument.Parse(Decode(parts[0]));
            if (header.RootElement.GetProperty("alg").GetString() != "RS256") return null;
            var key = await KeyOf(header.RootElement.GetProperty("kid").GetString()!);
            if (key is null) return null;

            using var rsa = RSA.Create();
            rsa.ImportParameters(key.Value);
            if (!rsa.VerifyData(Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]), Decode(parts[2]),
                    HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                return null;

            using var payload = JsonDocument.Parse(Decode(parts[1]));
            var body = payload.RootElement;
            string? issuer = body.GetProperty("iss").GetString();
            if (issuer is not ("accounts.google.com" or "https://accounts.google.com")) return null;
            if (body.GetProperty("aud").GetString() != clientId) return null;
            if (body.GetProperty("exp").GetInt64() <= DateTimeOffset.UtcNow.ToUnixTimeSeconds()) return null;
            // nonce shu qurilmaga bog'langan: o'g'irlangan token boshqa qurilmada ishlamaydi
            if (!body.TryGetProperty("nonce", out var given) || given.GetString() != nonce) return null;
            return body.GetProperty("sub").GetString();
        }
        catch (Exception e) when (e is FormatException or JsonException or KeyNotFoundException
            or InvalidOperationException or CryptographicException)
        {
            return null;
        }
    }

    // Google kalitlari vaqti-vaqti bilan almashadi: soatda bir yoki notanish kalit kelsa yangilanadi
    private async Task<RSAParameters?> KeyOf(string id)
    {
        await _lock.WaitAsync();
        try
        {
            var age = DateTime.UtcNow - _loaded;
            if (age > TimeSpan.FromHours(1) || (!_keys.ContainsKey(id) && age > TimeSpan.FromMinutes(1)))
            {
                using var json = JsonDocument.Parse(await _keySource());
                _keys = json.RootElement.GetProperty("keys").EnumerateArray().ToDictionary(
                    k => k.GetProperty("kid").GetString()!,
                    k => new RSAParameters
                    {
                        Modulus = Decode(k.GetProperty("n").GetString()!),
                        Exponent = Decode(k.GetProperty("e").GetString()!)
                    });
                _loaded = DateTime.UtcNow;
            }
            return _keys.TryGetValue(id, out var key) ? key : null;
        }
        finally { _lock.Release(); }
    }

    private static byte[] Decode(string text)
    {
        string base64 = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight((base64.Length + 3) / 4 * 4, '='));
    }
}
