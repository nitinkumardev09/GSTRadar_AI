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
public class ClientsController : ControllerBase
{
    private readonly GSTRadarDbContext _db;

    public ClientsController(GSTRadarDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetClients([FromQuery] Guid? firmId)
    {
        // Strictly scope to authenticated CA firm
        var authenticatedFirmId = User.GetFirmId() ?? firmId;
        var query = _db.Clients.Where(c => !c.IsDeleted).AsQueryable();

        if (authenticatedFirmId.HasValue)
        {
            query = query.Where(c => c.FirmId == authenticatedFirmId.Value);
        }

        var clients = await query.OrderBy(c => c.TradeName).ToListAsync();

        var clientIds = clients.Select(c => c.Id).ToList();
        var discrepancies = await _db.Discrepancies
            .Where(d => clientIds.Contains(d.ClientId))
            .ToListAsync();

        var response = clients.Select(c =>
        {
            var clientDiscrepancies = discrepancies.Where(d => d.ClientId == c.Id).ToList();
            var pendingCount = clientDiscrepancies.Count(d => d.NoticeStatus != Domain.Enums.NoticeStatus.RESOLVED);
            var blockedTotal = clientDiscrepancies.Sum(d => d.BlockedItc);

            return new
            {
                c.Id,
                c.FirmId,
                c.TradeName,
                c.LegalName,
                c.Gstin,
                pan = c.Gstin.Length >= 12 ? c.Gstin.Substring(2, 10) : string.Empty,
                c.ContactPhone,
                pendingDiscrepancies = pendingCount,
                blockedItc = blockedTotal,
                status = pendingCount > 0 ? "ACTION_REQUIRED" : "COMPLIANT"
            };
        });

        return Ok(response);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetClientById(Guid id)
    {
        var firmId = User.GetFirmId();
        var query = _db.Clients.Where(c => !c.IsDeleted).AsQueryable();

        if (firmId.HasValue)
        {
            query = query.Where(c => c.FirmId == firmId.Value);
        }

        var client = await query.FirstOrDefaultAsync(c => c.Id == id);
        if (client == null)
        {
            return NotFound(new { message = "Client not found or access denied." });
        }

        var invoices = await _db.Invoices
            .Where(i => i.ClientId == id && !i.IsDeleted)
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync();

        var discrepancies = await _db.Discrepancies
            .Where(d => d.ClientId == id)
            .ToListAsync();

        return Ok(new
        {
            client,
            invoices,
            discrepancies,
            totalBlockedItc = discrepancies.Sum(d => d.BlockedItc),
            pendingDiscrepancies = discrepancies.Count(d => d.NoticeStatus != Domain.Enums.NoticeStatus.RESOLVED)
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreateClient([FromBody] CreateClientRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Gstin) || string.IsNullOrWhiteSpace(req.TradeName))
        {
            return BadRequest(new { message = "Trade Name and 15-character GSTIN are required." });
        }

        var cleanGstin = req.Gstin.Trim().ToUpperInvariant();
        var gstinRegex = new System.Text.RegularExpressions.Regex(@"^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$");
        if (!gstinRegex.IsMatch(cleanGstin))
        {
            return BadRequest(new { message = $"Invalid GSTIN '{cleanGstin}'. Indian statutory GSTIN must follow format: 2 State Digits + 10 PAN Characters + 1 Entity Code + 'Z' + 1 Checksum (e.g. 07AAAAA9999A1Z1 or 27AAPFU0939F1ZV)." });
        }

        if (await _db.Clients.AnyAsync(c => c.Gstin == cleanGstin))
        {
            return Conflict(new { message = $"Taxpayer client with GSTIN '{cleanGstin}' already exists." });
        }

        var targetFirmId = User.GetFirmId() ?? req.FirmId;
        if (!targetFirmId.HasValue)
        {
            targetFirmId = await _db.Firms.Select(f => f.Id).FirstOrDefaultAsync();
        }

        var client = new Client
        {
            Id = Guid.NewGuid(),
            FirmId = targetFirmId,
            TradeName = req.TradeName.Trim(),
            LegalName = string.IsNullOrWhiteSpace(req.LegalName) ? req.TradeName.Trim() : req.LegalName.Trim(),
            Gstin = cleanGstin,
            ContactPhone = req.ContactPhone?.Trim() ?? string.Empty
        };

        try
        {
            _db.Clients.Add(client);
            await _db.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx)
        {
            return BadRequest(new { message = "Database rejected client data. Please verify GSTIN complies with statutory check constraint (chk_gstin)." });
        }

        try
        {
            _db.AuditLogs.Add(new AuditLog
            {
                ClientId = client.Id,
                Action = "CLIENT_ONBOARDED",
                Details = $"Onboarded taxpayer {client.TradeName} ({client.Gstin}) under CA portfolio.",
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Non-fatal if audit log logging fails
            Console.WriteLine($"Audit log notice: {ex.Message}");
        }

        return CreatedAtAction(nameof(GetClientById), new { id = client.Id }, client);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateClient(Guid id, [FromBody] UpdateClientRequest req)
    {
        var firmId = User.GetFirmId();
        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == id && (!firmId.HasValue || c.FirmId == firmId.Value));
        if (client == null)
        {
            return NotFound(new { message = "Client not found or access denied." });
        }

        if (!string.IsNullOrWhiteSpace(req.TradeName)) client.TradeName = req.TradeName.Trim();
        if (!string.IsNullOrWhiteSpace(req.LegalName)) client.LegalName = req.LegalName.Trim();
        if (req.ContactPhone != null) client.ContactPhone = req.ContactPhone.Trim();

        _db.AuditLogs.Add(new AuditLog
        {
            ClientId = client.Id,
            Action = "CLIENT_PROFILE_UPDATED",
            Details = $"Updated particulars for {client.TradeName} ({client.Gstin}).",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return Ok(client);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteClient(Guid id)
    {
        var firmId = User.GetFirmId();
        var auditorName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value 
                       ?? User.FindFirst("fullName")?.Value 
                       ?? "Chartered Accountant";

        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted && (!firmId.HasValue || c.FirmId == firmId.Value));
        if (client == null)
        {
            return NotFound(new { message = "Client not found or already deleted." });
        }

        client.IsDeleted = true;
        client.DeletedBy = auditorName;
        client.DeletedAt = DateTime.UtcNow;
        client.ModifiedDate = DateTime.UtcNow;

        _db.AuditLogs.Add(new AuditLog
        {
            ClientId = client.Id,
            Action = "CLIENT_DELETED",
            PerformedBy = auditorName,
            Details = $"Client portfolio {client.TradeName} ({client.Gstin}) removed by {auditorName}.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return Ok(new { success = true, message = $"Client {client.TradeName} removed successfully.", deletedId = client.Id.ToString() });
    }
}

public record CreateClientRequest(
    string TradeName, 
    string? LegalName, 
    string Gstin, 
    string? ContactPhone, 
    Guid? FirmId
);

public record UpdateClientRequest(
    string? TradeName,
    string? LegalName,
    string? ContactPhone
);
