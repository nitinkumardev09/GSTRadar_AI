using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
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
        var query = _db.Clients.AsQueryable();
        if (firmId.HasValue)
        {
            query = query.Where(c => c.FirmId == firmId.Value);
        }

        var clients = await query.ToListAsync();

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
        var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == id);
        if (client == null)
        {
            return NotFound(new { message = "Client not found." });
        }

        var invoices = await _db.Invoices
            .Where(i => i.ClientId == id)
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

        var cleanGstin = req.Gstin.Trim().ToUpper();
        if (await _db.Clients.AnyAsync(c => c.Gstin == cleanGstin))
        {
            return Conflict(new { message = $"Client with GSTIN '{cleanGstin}' already exists." });
        }

        var client = new Client
        {
            Id = Guid.NewGuid(),
            FirmId = req.FirmId,
            TradeName = req.TradeName.Trim(),
            LegalName = string.IsNullOrWhiteSpace(req.LegalName) ? req.TradeName.Trim() : req.LegalName.Trim(),
            Gstin = cleanGstin,
            ContactPhone = req.ContactPhone?.Trim() ?? string.Empty
        };

        _db.Clients.Add(client);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetClientById), new { id = client.Id }, client);
    }
}

public record CreateClientRequest(
    string TradeName, 
    string? LegalName, 
    string Gstin, 
    string? ContactPhone, 
    Guid? FirmId
);
