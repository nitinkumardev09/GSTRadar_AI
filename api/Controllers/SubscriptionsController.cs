using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Enums;
using GSTRadar.Api.Extensions;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SubscriptionsController : ControllerBase
{
    private readonly GSTRadarDbContext _db;

    public SubscriptionsController(GSTRadarDbContext db)
    {
        _db = db;
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrentSubscription([FromQuery] Guid? firmId)
    {
        var targetFirmId = User.GetFirmId() ?? firmId;
        var query = _db.Subscriptions.AsQueryable();
        if (targetFirmId.HasValue)
        {
            query = query.Where(s => s.FirmId == targetFirmId.Value);
        }

        var sub = await query.OrderByDescending(s => s.CreatedAt).FirstOrDefaultAsync();
        if (sub == null)
        {
            // If firm exists without a subscription, create initial Firm Pro subscription
            if (targetFirmId.HasValue)
            {
                sub = new Domain.Entities.Subscription
                {
                    FirmId = targetFirmId.Value,
                    PlanTier = PlanTier.FIRM_PRO,
                    BillingCycle = "MONTHLY",
                    Price = 2999.00m,
                    ScansQuota = 2500,
                    ScansUsed = 0,
                    Status = SubscriptionStatus.ACTIVE,
                    RenewalDate = DateTime.UtcNow.AddDays(30)
                };
                _db.Subscriptions.Add(sub);
                await _db.SaveChangesAsync();
            }
            else
            {
                return NotFound(new { message = "No active subscription found for CA firm." });
            }
        }

        return Ok(new
        {
            sub.Id,
            sub.FirmId,
            planTier = sub.PlanTier.ToString(),
            sub.BillingCycle,
            sub.Price,
            sub.ScansQuota,
            sub.ScansUsed,
            scansRemaining = Math.Max(0, sub.ScansQuota - sub.ScansUsed),
            status = sub.Status.ToString(),
            sub.StartDate,
            sub.RenewalDate
        });
    }

    [HttpPost("buy-surge-pack")]
    public async Task<IActionResult> BuySurgePack([FromBody] SurgePackRequest req)
    {
        var targetFirmId = User.GetFirmId() ?? req.FirmId;
        var sub = await _db.Subscriptions
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(s => !targetFirmId.HasValue || s.FirmId == targetFirmId.Value);

        if (sub == null)
        {
            return NotFound(new { message = "Subscription not found." });
        }

        sub.ScansQuota += 100;
        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Surge Pack (+100 On-Demand Scans) added successfully for ₹499!",
            sub.ScansQuota,
            sub.ScansUsed,
            scansRemaining = Math.Max(0, sub.ScansQuota - sub.ScansUsed)
        });
    }

    [HttpPost("select-plan")]
    public async Task<IActionResult> SelectPlan([FromBody] ChangePlanRequest req)
    {
        var targetFirmId = User.GetFirmId() ?? req.FirmId;
        var sub = await _db.Subscriptions
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(s => !targetFirmId.HasValue || s.FirmId == targetFirmId.Value);

        if (sub == null)
        {
            return NotFound(new { message = "Subscription not found." });
        }

        if (Enum.TryParse<PlanTier>(req.PlanTier, true, out var newTier))
        {
            sub.PlanTier = newTier;
            sub.Price = newTier switch
            {
                PlanTier.STARTER => 1299.00m,
                PlanTier.FIRM_PRO => 2999.00m,
                PlanTier.ENTERPRISE => 5999.00m,
                _ => 2999.00m
            };
            sub.ScansQuota = newTier switch
            {
                PlanTier.STARTER => 300,
                PlanTier.FIRM_PRO => 2500,
                PlanTier.ENTERPRISE => 10000,
                _ => 2500
            };
            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = $"Plan updated to {newTier} successfully!",
                planTier = sub.PlanTier.ToString(),
                sub.Price,
                sub.ScansQuota
            });
        }

        return BadRequest(new { message = "Invalid plan tier. Choose STARTER, FIRM_PRO, or ENTERPRISE." });
    }
}

public record SurgePackRequest(Guid? FirmId);
public record ChangePlanRequest(string PlanTier, Guid? FirmId);
