using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GSTRadar.Api.Domain.Entities;

namespace GSTRadar.Api.Services;

public interface IJwtTokenService
{
    string GenerateToken(User user, Firm? firm);
    bool ValidateToken(string token, out Dictionary<string, object>? claims);
}

public class JwtTokenService : IJwtTokenService
{
    private readonly byte[] _secretKey;
    private const string Issuer = "GSTRadar_AI_CA_Station";
    private const string Audience = "GSTRadar_CA_Auditors";

    public JwtTokenService(IConfiguration config)
    {
        var secret = config["Jwt:SecretKey"] ?? "GSTRadar_AI_Super_Secret_Key_For_Zero_Cloud_Egress_Section_16_2_aa_CA_Recon_Platform_2026_Beast_Mode!";
        _secretKey = Encoding.UTF8.GetBytes(secret);
    }

    public string GenerateToken(User user, Firm? firm)
    {
        var header = new Dictionary<string, string>
        {
            { "alg", "HS256" },
            { "typ", "JWT" }
        };

        var now = DateTimeOffset.UtcNow;
        var exp = now.AddDays(7); // 7-day session validity with remember-me

        var payload = new Dictionary<string, object>
        {
            { "sub", user.Id.ToString() },
            { "email", user.Email },
            { "name", user.FullName },
            { "role", user.Role.ToString() },
            { "avatar", user.Avatar },
            { "firm_id", user.FirmId.ToString() },
            { "firm_name", firm?.FirmName ?? string.Empty },
            { "frn", firm?.Frn ?? string.Empty },
            { "city", firm?.City ?? string.Empty },
            { "iat", now.ToUnixTimeSeconds() },
            { "exp", exp.ToUnixTimeSeconds() },
            { "iss", Issuer },
            { "aud", Audience }
        };

        var headerJson = JsonSerializer.Serialize(header);
        var payloadJson = JsonSerializer.Serialize(payload);

        var headerEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadEncoded = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

        var unsignedToken = $"{headerEncoded}.{payloadEncoded}";
        using var hmac = new HMACSHA256(_secretKey);
        var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsignedToken));
        var signatureEncoded = Base64UrlEncode(signatureBytes);

        return $"{unsignedToken}.{signatureEncoded}";
    }

    public bool ValidateToken(string token, out Dictionary<string, object>? claims)
    {
        claims = null;
        if (string.IsNullOrWhiteSpace(token)) return false;

        var parts = token.Split('.');
        if (parts.Length != 3) return false;

        var unsignedToken = $"{parts[0]}.{parts[1]}";
        using var hmac = new HMACSHA256(_secretKey);
        var expectedSigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsignedToken));
        var expectedSig = Base64UrlEncode(expectedSigBytes);

        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(parts[2]), 
            Encoding.UTF8.GetBytes(expectedSig)))
        {
            return false;
        }

        try
        {
            var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
            claims = JsonSerializer.Deserialize<Dictionary<string, object>>(payloadJson);
            if (claims == null) return false;

            if (claims.TryGetValue("exp", out var expObj))
            {
                var expSeconds = Convert.ToInt64(expObj.ToString());
                var expTime = DateTimeOffset.FromUnixTimeSeconds(expSeconds);
                if (DateTimeOffset.UtcNow > expTime)
                {
                    return false; // Expired token
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string Base64UrlEncode(byte[] input)
    {
        var output = Convert.ToBase64String(input);
        output = output.Split('=')[0]; // Remove padding
        output = output.Replace('+', '-'); // 62nd char of encoding
        output = output.Replace('/', '_'); // 63rd char of encoding
        return output;
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var output = input.Replace('-', '+').Replace('_', '/');
        switch (output.Length % 4)
        {
            case 2: output += "=="; break;
            case 3: output += "="; break;
        }
        return Convert.FromBase64String(output);
    }
}
