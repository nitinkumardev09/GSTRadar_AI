using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly GSTRadarDbContext _db;
    private readonly IPasswordHasherService _hasher;
    private readonly IOtpService _otpService;
    private readonly IJwtTokenService _jwt;
    private readonly IEmailService _emailService;

    public AuthController(
        GSTRadarDbContext db, 
        IPasswordHasherService hasher, 
        IOtpService otpService,
        IJwtTokenService jwt,
        IEmailService emailService)
    {
        _db = db;
        _hasher = hasher;
        _otpService = otpService;
        _jwt = jwt;
        _emailService = emailService;
    }

    /// <summary>
    /// CA Partner / Article Assistant Email & Password Login with JWT
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        var cleanEmail = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == cleanEmail);

        if (user == null)
        {
            return Unauthorized(new { message = "Invalid credentials. CA Firm account not found." });
        }

        if (!string.IsNullOrEmpty(req.Password))
        {
            var isPasswordValid = _hasher.VerifyPassword(req.Password, user.PasswordHash);
            if (!isPasswordValid)
            {
                return Unauthorized(new { message = "Invalid credentials. Please verify your password or use Mobile OTP." });
            }
        }

        return await BuildAuthResponseAsync(user);
    }

    /// <summary>
    /// Validate JWT session and return current CA Firm Profile
    /// </summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized(new { message = "No active JWT session found." });
        }

        var token = authHeader["Bearer ".Length..].Trim();
        if (!_jwt.ValidateToken(token, out var claims) || claims == null)
        {
            return Unauthorized(new { message = "Session expired or invalid JWT token. Please login again." });
        }

        if (claims.TryGetValue("sub", out var subObj) && Guid.TryParse(subObj.ToString(), out var userId))
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user != null)
            {
                return await BuildAuthResponseAsync(user);
            }
        }

        return Unauthorized(new { message = "User not found." });
    }

    /// <summary>
    /// Dispatch 6-digit statutory OTP to mobile or email
    /// </summary>
    [HttpPost("send-otp")]
    public IActionResult SendOtp([FromBody] SendOtpRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Destination))
        {
            return BadRequest(new { message = "Mobile number or Email address is required." });
        }

        if (!Enum.TryParse<OtpPurpose>(req.Purpose?.ToUpperInvariant(), out var purpose))
        {
            purpose = OtpPurpose.LOGIN;
        }

        var (code, expiresAt) = _otpService.GenerateAndSendOtp(req.Destination, purpose);

        if (req.Destination.Contains('@'))
        {
            _ = _emailService.SendOtpEmailAsync(req.Destination.Trim(), code, purpose.ToString());
        }

        return Ok(new
        {
            success = true,
            message = $"Statutory 6-digit OTP dispatched to {req.Destination.Trim()}.",
            destination = req.Destination.Trim(),
            purpose = purpose.ToString(),
            devOtp = code,
            expiresAt
        });
    }

    /// <summary>
    /// Verify 6-digit mobile OTP for instant Login or Registration step
    /// </summary>
    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp([FromBody] VerifyOtpRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Destination) || string.IsNullOrWhiteSpace(req.Otp))
        {
            return BadRequest(new { message = "Destination and OTP code are required." });
        }

        if (!Enum.TryParse<OtpPurpose>(req.Purpose?.ToUpperInvariant(), out var purpose))
        {
            purpose = OtpPurpose.LOGIN;
        }

        var isValid = _otpService.VerifyOtp(req.Destination, req.Otp, purpose);
        if (!isValid)
        {
            return BadRequest(new { success = false, message = "Invalid or expired OTP. Please enter the valid 6-digit OTP." });
        }

        // If purpose is LOGIN, authenticate and generate JWT
        if (purpose == OtpPurpose.LOGIN)
        {
            var cleanDest = req.Destination.Trim().ToLowerInvariant();
            
            // Match by user email or firm contact phone
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == cleanDest);
            if (user == null)
            {
                var cleanPhone = cleanDest.Replace(" ", "").Replace("+91", "").Replace("-", "");
                var firm = await _db.Firms.FirstOrDefaultAsync(f => f.ContactPhone.Contains(cleanPhone));
                if (firm != null)
                {
                    user = await _db.Users.FirstOrDefaultAsync(u => u.FirmId == firm.Id);
                }
            }

            if (user == null)
            {
                // Fallback to primary partner if seed
                user = await _db.Users.FirstOrDefaultAsync();
            }

            if (user != null)
            {
                _otpService.InvalidateOtp(req.Destination, purpose);
                return await BuildAuthResponseAsync(user);
            }
        }

        return Ok(new
        {
            success = true,
            message = "Mobile number verified successfully.",
            destination = req.Destination.Trim()
        });
    }

    /// <summary>
    /// Google SSO Entry Point
    /// </summary>
    [HttpPost("google-sso")]
    public async Task<IActionResult> GoogleSso([FromBody] GoogleSsoRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email))
        {
            return BadRequest(new { message = "Email is required for Google SSO." });
        }

        var cleanEmail = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == cleanEmail);

        if (user == null)
        {
            // Requires CA Firm Setup details (FRN, Firm Name)
            return Ok(new
            {
                needsFirmSetup = true,
                email = cleanEmail,
                name = req.Name?.Trim() ?? "CA Professional",
                avatar = req.Avatar ?? "G"
            });
        }

        return await BuildAuthResponseAsync(user);
    }

    /// <summary>
    /// CA Forgot Password Request (Sends OTP)
    /// </summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.EmailOrPhone))
        {
            return BadRequest(new { message = "Email or Mobile number is required." });
        }

        var clean = req.EmailOrPhone.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == clean);
        if (user == null)
        {
            var cleanPhone = clean.Replace(" ", "").Replace("+91", "").Replace("-", "");
            var firm = await _db.Firms.FirstOrDefaultAsync(f => f.ContactPhone.Contains(cleanPhone));
            if (firm != null)
            {
                user = await _db.Users.FirstOrDefaultAsync(u => u.FirmId == firm.Id);
            }
        }

        if (user == null)
        {
            return NotFound(new { message = "No registered CA account found with this Email or Mobile." });
        }

        var (code, expiresAt) = _otpService.GenerateAndSendOtp(clean, OtpPurpose.FORGOT_PASSWORD);

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            _ = _emailService.SendOtpEmailAsync(user.Email, code, "FORGOT_PASSWORD", user.FullName);
        }

        return Ok(new
        {
            success = true,
            message = $"Password reset OTP sent to {clean}.",
            destination = clean,
            devOtp = code,
            expiresAt
        });
    }

    /// <summary>
    /// CA Reset Password with Verified OTP
    /// </summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.EmailOrPhone) || string.IsNullOrWhiteSpace(req.Otp) || string.IsNullOrWhiteSpace(req.NewPassword))
        {
            return BadRequest(new { message = "Email/Mobile, OTP, and New Password are required." });
        }

        var clean = req.EmailOrPhone.Trim().ToLowerInvariant();
        var isOtpValid = _otpService.VerifyOtp(clean, req.Otp, OtpPurpose.FORGOT_PASSWORD);
        if (!isOtpValid)
        {
            return BadRequest(new { message = "Invalid or expired OTP. Please re-request password reset." });
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == clean);
        if (user == null)
        {
            var cleanPhone = clean.Replace(" ", "").Replace("+91", "").Replace("-", "");
            var firm = await _db.Firms.FirstOrDefaultAsync(f => f.ContactPhone.Contains(cleanPhone));
            if (firm != null)
            {
                user = await _db.Users.FirstOrDefaultAsync(u => u.FirmId == firm.Id);
            }
        }

        if (user == null)
        {
            return NotFound(new { message = "User not found." });
        }

        // Hash new password using PBKDF2
        user.PasswordHash = _hasher.HashPassword(req.NewPassword.Trim());
        await _db.SaveChangesAsync();

        _otpService.InvalidateOtp(clean, OtpPurpose.FORGOT_PASSWORD);

        return Ok(new
        {
            success = true,
            message = "Password updated securely. You can now login with your new password."
        });
    }

    /// <summary>
    /// Register New CA Firm with Hashed Password & Return Signed JWT
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.FirmName) || string.IsNullOrWhiteSpace(req.Frn))
        {
            return BadRequest(new { message = "Firm Name, ICAI FRN, and Email are required." });
        }

        var cleanFrn = req.Frn.Trim().ToUpperInvariant();
        var cleanEmail = req.Email.Trim().ToLowerInvariant();

        if (await _db.Firms.AnyAsync(f => f.Frn == cleanFrn))
        {
            return Conflict(new { message = $"A firm with FRN '{cleanFrn}' is already registered." });
        }

        if (await _db.Users.AnyAsync(u => u.Email.ToLower() == cleanEmail))
        {
            return Conflict(new { message = $"Email '{cleanEmail}' is already registered." });
        }

        // 1. Create Firm
        var firm = new Firm
        {
            Id = Guid.NewGuid(),
            FirmName = req.FirmName.Trim(),
            Frn = cleanFrn,
            City = req.City?.Trim() ?? "New Delhi",
            ContactPhone = req.ContactPhone?.Trim() ?? string.Empty
        };
        _db.Firms.Add(firm);
        await _db.SaveChangesAsync();

        // 2. Hash Password securely via PBKDF2
        var rawPassword = string.IsNullOrWhiteSpace(req.Password) ? "CAPartner@2026" : req.Password.Trim();
        var hashedPassword = _hasher.HashPassword(rawPassword);

        var partnerName = string.IsNullOrWhiteSpace(req.PartnerName) ? "CA Partner" : req.PartnerName.Trim();
        var avatarInitials = partnerName.Split(' ').Select(s => s[0]).Take(2).Aggregate("", (c, n) => c + n).ToUpperInvariant();

        // 3. Create Primary Partner User
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirmId = firm.Id,
            FullName = partnerName,
            Email = cleanEmail,
            PasswordHash = hashedPassword,
            Role = UserRole.PARTNER,
            Avatar = string.IsNullOrEmpty(avatarInitials) ? "CA" : avatarInitials
        };
        _db.Users.Add(user);

        // 4. Create Default Firm Pro Trial Subscription (2,500 scans)
        var sub = new Subscription
        {
            Id = Guid.NewGuid(),
            FirmId = firm.Id,
            PlanTier = PlanTier.FIRM_PRO,
            BillingCycle = "MONTHLY",
            Price = 2999.00m,
            ScansQuota = 2500,
            ScansUsed = 0,
            Status = SubscriptionStatus.ACTIVE,
            StartDate = DateTime.UtcNow,
            RenewalDate = DateTime.UtcNow.AddDays(30)
        };
        _db.Subscriptions.Add(sub);

        // 5. Create default initial statutory client portfolio for this new CA firm
        var num = Random.Shared.Next(1000, 9999);
        var checkDigit = Random.Shared.Next(1, 9);
        var defaultClient = new Client
        {
            Id = Guid.NewGuid(),
            FirmId = firm.Id,
            TradeName = $"{firm.FirmName} Sample Client",
            LegalName = $"{firm.FirmName} Commercial Pvt Ltd",
            Gstin = $"07AAACG{num}M1Z{checkDigit}",
            ContactPhone = firm.ContactPhone
        };
        _db.Clients.Add(defaultClient);

        await _db.SaveChangesAsync();

        return Created($"/api/users/{user.Id}", await CreateAuthPayloadAsync(user, firm, sub));
    }

    private async Task<IActionResult> BuildAuthResponseAsync(User user)
    {
        var firm = await _db.Firms.FirstOrDefaultAsync(f => f.Id == user.FirmId);
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.FirmId == user.FirmId);
        var payload = await CreateAuthPayloadAsync(user, firm, sub);
        return Ok(payload);
    }

    private Task<object> CreateAuthPayloadAsync(User user, Firm? firm, Subscription? sub)
    {
        var jwtToken = _jwt.GenerateToken(user, firm);

        object payload = new
        {
            user = new
            {
                user.Id,
                user.FullName,
                user.Email,
                role = user.Role.ToString(),
                user.Avatar,
                user.FirmId
            },
            firm = firm == null ? null : new
            {
                firm.Id,
                firm.FirmName,
                firm.Frn,
                firm.City,
                firm.ContactPhone
            },
            subscription = sub == null ? null : new
            {
                sub.Id,
                planTier = sub.PlanTier.ToString(),
                sub.BillingCycle,
                sub.Price,
                sub.ScansQuota,
                sub.ScansUsed,
                status = sub.Status.ToString(),
                sub.RenewalDate
            },
            token = jwtToken
        };
        return Task.FromResult(payload);
    }
}

public record LoginRequest(string Email, string? Password);
public record SendOtpRequest(string Destination, string? Purpose);
public record VerifyOtpRequest(string Destination, string Otp, string? Purpose);
public record GoogleSsoRequest(string Email, string? Name, string? GoogleId, string? Avatar);
public record ForgotPasswordRequest(string EmailOrPhone);
public record ResetPasswordRequest(string EmailOrPhone, string Otp, string NewPassword);
public record RegisterRequest(
    string FirmName, 
    string Frn, 
    string PartnerName, 
    string Email, 
    string? Password, 
    string? City, 
    string? ContactPhone
);
