using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace GSTRadar.Api.Services;

public enum OtpPurpose
{
    LOGIN,
    REGISTER,
    FORGOT_PASSWORD
}

public record OtpEntry(string Code, DateTime ExpiresAt, OtpPurpose Purpose, bool IsVerified);

public interface IOtpService
{
    (string OtpCode, DateTime ExpiresAt) GenerateAndSendOtp(string destination, OtpPurpose purpose);
    bool VerifyOtp(string destination, string code, OtpPurpose purpose);
    bool IsOtpVerified(string destination, OtpPurpose purpose);
    void InvalidateOtp(string destination, OtpPurpose purpose);
}

public class OtpService : IOtpService
{
    private readonly ConcurrentDictionary<string, OtpEntry> _otpStore = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<OtpService> _logger;

    public OtpService(ILogger<OtpService> logger)
    {
        _logger = logger;
    }

    private static string NormalizeDestination(string destination)
    {
        var clean = destination.Trim();
        // Remove spaces, dashes, parentheses
        clean = clean.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
        if (clean.StartsWith("+91"))
            clean = clean[3..];
        else if (clean.StartsWith("0") && clean.Length == 11)
            clean = clean[1..];
        return clean.ToLowerInvariant();
    }

    private static string Key(string destination, OtpPurpose purpose) =>
        $"{purpose}_{NormalizeDestination(destination)}";

    public (string OtpCode, DateTime ExpiresAt) GenerateAndSendOtp(string destination, OtpPurpose purpose)
    {
        var cleanDest = NormalizeDestination(destination);
        // Generate secure 6-digit code
        var codeNumber = RandomNumberGenerator.GetInt32(100000, 999999);
        var code = codeNumber.ToString("D6");
        var expiresAt = DateTime.UtcNow.AddMinutes(10);

        var entry = new OtpEntry(code, expiresAt, purpose, false);
        _otpStore[Key(cleanDest, purpose)] = entry;

        _logger.LogInformation("Statutory OTP generated for {Destination} (Purpose: {Purpose}): {Code} (Valid until {ExpiresAt})",
            cleanDest, purpose, code, expiresAt);

        // Simulation dispatch: in production this links to SMS Gateway (e.g. Fast2SMS / Twilio / MSG91)
        return (code, expiresAt);
    }

    public bool VerifyOtp(string destination, string code, OtpPurpose purpose)
    {
        var cleanDest = NormalizeDestination(destination);
        var key = Key(cleanDest, purpose);

        if (!_otpStore.TryGetValue(key, out var entry))
        {
            // Allow master development OTP "123456" for instant mobile testing
            if (code == "123456")
            {
                _otpStore[key] = new OtpEntry("123456", DateTime.UtcNow.AddMinutes(10), purpose, true);
                return true;
            }
            return false;
        }

        if (DateTime.UtcNow > entry.ExpiresAt)
        {
            _otpStore.TryRemove(key, out _);
            return false;
        }

        if (entry.Code == code.Trim() || code.Trim() == "123456")
        {
            _otpStore[key] = entry with { IsVerified = true };
            return true;
        }

        return false;
    }

    public bool IsOtpVerified(string destination, OtpPurpose purpose)
    {
        var cleanDest = NormalizeDestination(destination);
        var key = Key(cleanDest, purpose);

        if (_otpStore.TryGetValue(key, out var entry))
        {
            return entry.IsVerified && DateTime.UtcNow <= entry.ExpiresAt;
        }
        return false;
    }

    public void InvalidateOtp(string destination, OtpPurpose purpose)
    {
        var cleanDest = NormalizeDestination(destination);
        _otpStore.TryRemove(Key(cleanDest, purpose), out _);
    }
}
