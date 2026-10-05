using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly GSTRadarDbContext _db;
    private readonly IReconEngine _reconEngine;
    private readonly IWhatsAppService _whatsAppService;

    public InvoicesController(GSTRadarDbContext db, IReconEngine reconEngine, IWhatsAppService whatsAppService)
    {
        _db = db;
        _reconEngine = reconEngine;
        _whatsAppService = whatsAppService;
    }

    [HttpGet]
    public async Task<IActionResult> GetInvoices([FromQuery] Guid? clientId)
    {
        var query = _db.Invoices.AsQueryable();
        if (clientId.HasValue)
        {
            query = query.Where(i => i.ClientId == clientId.Value);
        }

        var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        return Ok(invoices);
    }

    [HttpGet("sample-discrepancies")]
    public async Task<IActionResult> GetSampleDiscrepancies([FromQuery] Guid? clientId)
    {
        var query = _db.Invoices.AsQueryable();
        if (clientId.HasValue)
        {
            query = query.Where(i => i.ClientId == clientId.Value);
        }

        var invoices = await query.ToListAsync();

        if (!invoices.Any())
        {
            // Fallback sample if no client invoices found
            return Ok(new[]
            {
                new {
                    id = "inv-101",
                    vendorName = "Apex Industrial Steels",
                    vendorGstin = "07AAACA1234F1Z8",
                    vendorPhone = "9876543210",
                    invoiceNumber = "INV-2024-884",
                    invoiceDate = "2026-09-18",
                    taxableValue = 245000m,
                    taxAmount = 44100m,
                    reconStatus = "NOT_IN_2B",
                    blockedItc = 44100m,
                    notes = "Vendor did not file GSTR-1 for Sep 2026. Complete ITC blocked under Sec 16(2)(aa)."
                }
            });
        }

        var response = invoices.Select(i => new
        {
            id = i.Id.ToString(),
            vendorName = i.VendorName,
            vendorGstin = i.VendorGstin,
            vendorPhone = i.VendorPhone,
            invoiceNumber = i.InvoiceNumber,
            invoiceDate = i.InvoiceDate.ToString("yyyy-MM-dd"),
            taxableValue = i.TaxableValue,
            taxAmount = i.TotalTax,
            reconStatus = i.ReconStatus.ToString(),
            blockedItc = i.BlockedItc,
            notes = i.ReconStatus == ReconStatus.MATCHED 
                ? "Reconciled with 100% eligibility. Fully matched with official GSTR-2B portal records."
                : $"Variance detected under Section 16(2)(aa). ₹{i.BlockedItc:N2} blocked."
        });

        return Ok(response);
    }

    [HttpPost("reconcile-scan")]
    public async Task<IActionResult> ReconcileScan([FromBody] ScanReconRequest req)
    {
        var outcome = _reconEngine.Evaluate(req.TaxableValue, req.TotalTax, req.PortalTaxable, req.PortalTax);
        
        string waUrl = string.Empty;
        if (outcome.BlockedItc > 0 && !string.IsNullOrWhiteSpace(req.VendorPhone))
        {
            waUrl = _whatsAppService.GenerateDeficiencyNoticeUrl(
                req.VendorPhone,
                req.VendorName,
                req.InvoiceNumber,
                outcome.BlockedItc
            );
        }

        // If a valid ClientId is provided, persist invoice, discrepancy & increment scan quota
        if (req.ClientId.HasValue)
        {
            var invoice = new Invoice
            {
                Id = Guid.NewGuid(),
                ClientId = req.ClientId.Value,
                VendorGstin = req.VendorGstin ?? "07AAACA1234F1Z8",
                VendorName = req.VendorName,
                VendorPhone = req.VendorPhone,
                InvoiceNumber = req.InvoiceNumber,
                InvoiceDate = DateTime.UtcNow,
                TaxableValue = req.TaxableValue,
                CgstAmount = req.TotalTax / 2,
                SgstAmount = req.TotalTax / 2,
                IgstAmount = 0,
                TotalAmount = req.TaxableValue + req.TotalTax,
                ReconStatus = outcome.Status,
                BlockedItc = outcome.BlockedItc
            };
            _db.Invoices.Add(invoice);

            if (outcome.BlockedItc > 0)
            {
                var discrepancy = new Discrepancy
                {
                    Id = Guid.NewGuid(),
                    InvoiceId = invoice.Id,
                    ClientId = req.ClientId.Value,
                    MismatchType = outcome.Status,
                    BlockedItc = outcome.BlockedItc,
                    Notes = outcome.Notes,
                    NoticeStatus = NoticeStatus.PENDING
                };
                _db.Discrepancies.Add(discrepancy);
            }

            // Record audit log
            _db.AuditLogs.Add(new AuditLog
            {
                ClientId = req.ClientId.Value,
                Action = "SCAN_RECONCILED",
                Details = $"Invoice #{req.InvoiceNumber} ({req.VendorName}) scanned. Status: {outcome.Status}, Blocked ITC: ₹{outcome.BlockedItc:N2}."
            });

            // Increment scans used on firm subscription if available
            var client = await _db.Clients.FirstOrDefaultAsync(c => c.Id == req.ClientId.Value);
            if (client?.FirmId != null)
            {
                var sub = await _db.Subscriptions.FirstOrDefaultAsync(s => s.FirmId == client.FirmId.Value);
                if (sub != null)
                {
                    sub.ScansUsed += 1;
                }
            }

            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            status = outcome.Status.ToString(),
            blockedItc = outcome.BlockedItc,
            notes = outcome.Notes,
            whatsappUrl = waUrl
        });
    }
}

public record ScanReconRequest(
    string VendorName, 
    string VendorPhone, 
    string InvoiceNumber, 
    decimal TaxableValue, 
    decimal TotalTax, 
    decimal? PortalTaxable, 
    decimal? PortalTax,
    string? VendorGstin = null,
    Guid? ClientId = null
);
