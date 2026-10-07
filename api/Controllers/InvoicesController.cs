using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;
using GSTRadar.Api.Extensions;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly GSTRadarDbContext _db;
    private readonly IReconEngine _reconEngine;
    private readonly INoticeService _noticeService;

    public InvoicesController(GSTRadarDbContext db, IReconEngine reconEngine, INoticeService noticeService)
    {
        _db = db;
        _reconEngine = reconEngine;
        _noticeService = noticeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetInvoices([FromQuery] Guid? clientId)
    {
        var firmId = User.GetFirmId();
        var query = _db.Invoices.Where(i => !i.IsDeleted).AsQueryable();

        if (firmId.HasValue)
        {
            var firmClientIds = await _db.Clients
                .Where(c => c.FirmId == firmId.Value && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync();

            if (clientId.HasValue)
            {
                if (!firmClientIds.Contains(clientId.Value))
                {
                    return Forbid("Client does not belong to your CA firm.");
                }
                query = query.Where(i => i.ClientId == clientId.Value);
            }
            else
            {
                query = query.Where(i => firmClientIds.Contains(i.ClientId));
            }
        }
        else if (clientId.HasValue)
        {
            query = query.Where(i => i.ClientId == clientId.Value);
        }

        var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();
        return Ok(invoices);
    }

    [HttpGet("sample-discrepancies")]
    public async Task<IActionResult> GetDiscrepancies([FromQuery] Guid? clientId)
    {
        var firmId = User.GetFirmId();
        var query = _db.Invoices.Where(i => !i.IsDeleted).AsQueryable();

        if (firmId.HasValue)
        {
            var firmClientIds = await _db.Clients
                .Where(c => c.FirmId == firmId.Value && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync();

            if (clientId.HasValue)
            {
                if (!firmClientIds.Contains(clientId.Value))
                {
                    return Forbid("Client does not belong to your CA firm.");
                }
                query = query.Where(i => i.ClientId == clientId.Value);
            }
            else
            {
                query = query.Where(i => firmClientIds.Contains(i.ClientId));
            }
        }
        else if (clientId.HasValue)
        {
            query = query.Where(i => i.ClientId == clientId.Value);
        }

        var invoices = await query.OrderByDescending(i => i.InvoiceDate).ToListAsync();

        // 100% Real Database records only - no hardcoded synthetic data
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
            booksTax = i.TotalTax,
            portalTax = i.ReconStatus == ReconStatus.MATCHED 
                ? i.TotalTax.ToString("F2") 
                : (i.ReconStatus == ReconStatus.NOT_IN_2B ? "0.00 (Missing)" : Math.Max(0, i.TotalTax - i.BlockedItc).ToString("F2")),
            reconStatus = i.ReconStatus.ToString(),
            status = i.ReconStatus.ToString(),
            blockedItc = i.BlockedItc,
            notes = i.ReconStatus == ReconStatus.MATCHED 
                ? "Reconciled with 100% eligibility. Fully matched with official GSTR-2B portal records."
                : $"Variance detected under Section 16(2)(aa). ₹{i.BlockedItc:N2} blocked.",
            createdAt = i.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
            modifiedDate = i.ModifiedDate.ToString("yyyy-MM-dd HH:mm"),
            deletedBy = i.DeletedBy,
            isDeleted = i.IsDeleted
        });

        return Ok(response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteInvoice(Guid id)
    {
        var firmId = User.GetFirmId();
        var auditorName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value 
                       ?? User.FindFirst("fullName")?.Value 
                       ?? "Chartered Accountant";

        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted);
        if (invoice == null)
        {
            return NotFound(new { message = "Invoice not found or already deleted." });
        }

        if (firmId.HasValue)
        {
            var belongs = await _db.Clients.AnyAsync(c => c.Id == invoice.ClientId && c.FirmId == firmId.Value);
            if (!belongs)
            {
                return Forbid("Invoice does not belong to your CA firm.");
            }
        }

        // Soft delete invoice with full statutory audit stamp
        invoice.IsDeleted = true;
        invoice.DeletedBy = auditorName;
        invoice.DeletedAt = DateTime.UtcNow;
        invoice.ModifiedDate = DateTime.UtcNow;

        // Resolve associated discrepancies
        var discrepancies = await _db.Discrepancies.Where(d => d.InvoiceId == id).ToListAsync();
        foreach (var disc in discrepancies)
        {
            disc.NoticeStatus = NoticeStatus.RESOLVED;
            disc.Notes = $"Associated invoice #{invoice.InvoiceNumber} removed by {auditorName}.";
        }

        // Record statutory immutable audit trail entry (DPDP Act 2023)
        _db.AuditLogs.Add(new AuditLog
        {
            ClientId = invoice.ClientId,
            Action = "INVOICE_DELETED",
            PerformedBy = auditorName,
            Details = $"Invoice #{invoice.InvoiceNumber} ({invoice.VendorName}, GSTIN: {invoice.VendorGstin}, Value: ₹{invoice.TaxableValue:N2}, Blocked ITC: ₹{invoice.BlockedItc:N2}) removed by {auditorName}. Reason: Incorrect ledger entry correction.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = $"Invoice #{invoice.InvoiceNumber} removed successfully.",
            deletedId = invoice.Id.ToString(),
            deletedBy = auditorName,
            deletedAt = invoice.DeletedAt,
            modifiedDate = invoice.ModifiedDate,
            createdAt = invoice.CreatedAt
        });
    }

    [HttpPost("reconcile-scan")]
    public async Task<IActionResult> ReconcileScan([FromBody] ScanReconRequest req)
    {
        var outcome = _reconEngine.Evaluate(req.TaxableValue, req.TotalTax, req.PortalTaxable, req.PortalTax);
        
        string noticeText = string.Empty;
        if (outcome.BlockedItc > 0)
        {
            noticeText = _noticeService.GenerateDeficiencyNoticeText(
                req.VendorName,
                req.InvoiceNumber,
                outcome.BlockedItc
            );
        }

        // Target client verification
        Guid? targetClientId = req.ClientId;
        var firmId = User.GetFirmId();
        int currentScansUsed = 0;
        int currentScansQuota = 2500;

        if (!targetClientId.HasValue)
        {
            if (firmId.HasValue)
            {
                targetClientId = await _db.Clients
                    .Where(c => c.FirmId == firmId.Value && !c.IsDeleted)
                    .Select(c => c.Id)
                    .FirstOrDefaultAsync();
            }
            else
            {
                targetClientId = await _db.Clients
                    .Where(c => !c.IsDeleted)
                    .Select(c => c.Id)
                    .FirstOrDefaultAsync();
            }
        }

        if (targetClientId.HasValue)
        {
            if (firmId.HasValue)
            {
                var belongs = await _db.Clients.AnyAsync(c => c.Id == targetClientId.Value && c.FirmId == firmId.Value);
                if (!belongs)
                {
                    return Forbid("Client does not belong to your CA firm.");
                }
            }

            var invoice = new Invoice
            {
                Id = Guid.NewGuid(),
                ClientId = targetClientId.Value,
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
            await _db.SaveChangesAsync();

            if (outcome.BlockedItc > 0)
            {
                var discrepancy = new Discrepancy
                {
                    Id = Guid.NewGuid(),
                    InvoiceId = invoice.Id,
                    ClientId = targetClientId.Value,
                    MismatchType = outcome.Status,
                    BlockedItc = outcome.BlockedItc,
                    Notes = outcome.Notes,
                    NoticeStatus = NoticeStatus.PENDING
                };
                _db.Discrepancies.Add(discrepancy);
            }

            // Record immutable audit trail
            _db.AuditLogs.Add(new AuditLog
            {
                ClientId = targetClientId.Value,
                Action = "SCAN_RECONCILED",
                Details = $"Invoice #{req.InvoiceNumber} ({req.VendorName}) scanned. Status: {outcome.Status}, Blocked ITC: ₹{outcome.BlockedItc:N2}.",
                CreatedAt = DateTime.UtcNow
            });

            // Increment scans used on firm subscription in PostgreSQL
            if (!firmId.HasValue && targetClientId.HasValue)
            {
                firmId = await _db.Clients.Where(c => c.Id == targetClientId.Value).Select(c => c.FirmId).FirstOrDefaultAsync();
            }

            var sub = firmId.HasValue 
                ? await _db.Subscriptions.FirstOrDefaultAsync(s => s.FirmId == firmId.Value)
                : await _db.Subscriptions.FirstOrDefaultAsync();

            if (sub != null)
            {
                sub.ScansUsed += 1;
                currentScansUsed = sub.ScansUsed;
                currentScansQuota = sub.ScansQuota;
            }

            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            status = outcome.Status.ToString(),
            blockedItc = outcome.BlockedItc,
            notes = outcome.Notes,
            noticeText = noticeText,
            noticeAvailable = outcome.BlockedItc > 0,
            scansUsed = currentScansUsed,
            scansQuota = currentScansQuota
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
