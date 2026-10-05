using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly GSTRadarDbContext _db;

    public AuthController(GSTRadarDbContext db)
    {
        _db = db;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email))
        {
            return BadRequest(new { message = "Email is required." });
        }

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == req.Email.ToLower());

        if (user == null)
        {
            return Unauthorized(new { message = "Invalid email or credentials." });
        }

        var firm = await _db.Firms.FirstOrDefaultAsync(f => f.Id == user.FirmId);
        var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.FirmId == user.FirmId);

        return Ok(new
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
            token = $"gst_jwt_mock_{user.Id}_{DateTime.UtcNow.Ticks}"
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.FirmName) || string.IsNullOrWhiteSpace(req.Frn))
        {
            return BadRequest(new { message = "Firm Name, ICAI FRN, and Email are required." });
        }

        var cleanFrn = req.Frn.Trim().ToUpper();
        var cleanEmail = req.Email.Trim().ToLower();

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

        // 2. Create Primary Partner User
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirmId = firm.Id,
            FullName = string.IsNullOrWhiteSpace(req.PartnerName) ? "CA Partner" : req.PartnerName.Trim(),
            Email = cleanEmail,
            PasswordHash = "BCryptSampleHash" + (req.Password?.GetHashCode() ?? 0),
            Role = UserRole.PARTNER,
            Avatar = req.PartnerName?.Split(' ').Select(s => s[0]).Take(2).Aggregate("", (c, n) => c + n).ToUpper() ?? "CA"
        };
        _db.Users.Add(user);

        // 3. Create Default Firm Pro Trial Subscription (2,500 scans)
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

        await _db.SaveChangesAsync();

        return Created($"/api/users/{user.Id}", new
        {
            message = "Registration successful! CA Firm and Trial Subscription initialized.",
            user = new
            {
                user.Id,
                user.FullName,
                user.Email,
                role = user.Role.ToString(),
                user.Avatar,
                user.FirmId
            },
            firm = new
            {
                firm.Id,
                firm.FirmName,
                firm.Frn,
                firm.City,
                firm.ContactPhone
            },
            subscription = new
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
            token = $"gst_jwt_mock_{user.Id}_{DateTime.UtcNow.Ticks}"
        });
    }
}

public record LoginRequest(string Email, string? Password);
public record RegisterRequest(
    string FirmName, 
    string Frn, 
    string PartnerName, 
    string Email, 
    string? Password, 
    string? City, 
    string? ContactPhone
);
