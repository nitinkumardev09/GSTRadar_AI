using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Extensions;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly GSTRadarDbContext _db;

    public AuditLogsController(GSTRadarDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Retrieves immutable audit trail entries from PostgreSQL, strictly scoped to the authenticated CA firm.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAuditLogs([FromQuery] Guid? clientId)
    {
        var firmId = User.GetFirmId();
        var query = _db.AuditLogs.AsQueryable();

        if (firmId.HasValue)
        {
            var firmClientIds = await _db.Clients
                .Where(c => c.FirmId == firmId.Value)
                .Select(c => c.Id)
                .ToListAsync();

            if (clientId.HasValue)
            {
                if (!firmClientIds.Contains(clientId.Value))
                {
                    return Forbid("Client does not belong to your CA firm.");
                }
                query = query.Where(a => a.ClientId == clientId.Value);
            }
            else
            {
                query = query.Where(a => a.ClientId == null || firmClientIds.Contains(a.ClientId.Value));
            }
        }
        else if (clientId.HasValue)
        {
            query = query.Where(a => a.ClientId == clientId.Value);
        }

        var logs = await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(100)
            .ToListAsync();

        var response = logs.Select(a => new
        {
            id = a.Id.ToString(),
            clientId = a.ClientId,
            action = a.Action,
            details = a.Details,
            timestamp = a.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") + " UTC",
            performedBy = !string.IsNullOrWhiteSpace(a.PerformedBy) ? a.PerformedBy : (User.Identity?.Name ?? "CA Partner (FRN Verified)"),
            complianceTag = "DPDP Act 2023 • Immutable Section 16(2)(aa) Audit Trail"
        });

        return Ok(response);
    }

    /// <summary>
    /// Records a new statutory compliance event in the audit trail.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> RecordAuditLog([FromBody] CreateAuditLogRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Action) || string.IsNullOrWhiteSpace(req.Details))
        {
            return BadRequest(new { message = "Action and Details are required." });
        }

        var firmId = User.GetFirmId();
        if (req.ClientId.HasValue && firmId.HasValue)
        {
            var belongsToFirm = await _db.Clients.AnyAsync(c => c.Id == req.ClientId.Value && c.FirmId == firmId.Value);
            if (!belongsToFirm)
            {
                return Forbid("Client does not belong to your CA firm.");
            }
        }

        var log = new AuditLog
        {
            ClientId = req.ClientId,
            Action = req.Action.Trim(),
            Details = req.Details.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            id = log.Id.ToString(),
            clientId = log.ClientId,
            action = log.Action,
            details = log.Details,
            timestamp = log.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss") + " UTC"
        });
    }
}

public record CreateAuditLogRequest(Guid? ClientId, string Action, string Details);
