using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GSTRadar.Api.Data;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;
using GSTRadar.Api.Extensions;
using GSTRadar.Api.Services;
using System.Text.RegularExpressions;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReconController : ControllerBase
{
    private readonly GSTRadarDbContext _db;
    private readonly IReconEngine _reconEngine;
    private readonly IGstr2bParserService _parser;
    private readonly IPurchaseRegisterParserService _purchaseParser;
    private readonly INoticeService _noticeService;

    public ReconController(
        GSTRadarDbContext db,
        IReconEngine reconEngine,
        IGstr2bParserService parser,
        IPurchaseRegisterParserService purchaseParser,
        INoticeService noticeService)
    {
        _db = db;
        _reconEngine = reconEngine;
        _parser = parser;
        _purchaseParser = purchaseParser;
        _noticeService = noticeService;
    }

    /// <summary>
    /// Ingests client purchase register (Tally, Busy, SAP, Excel/CSV) into internal books.
    /// </summary>
    [HttpPost("upload-purchase-register")]
    public async Task<IActionResult> UploadPurchaseRegister([FromQuery] Guid? clientId, IFormFile? file)
    {
        var firmId = User.GetFirmId();
        var targetClientId = clientId ?? await _db.Clients
            .Where(c => !firmId.HasValue || c.FirmId == firmId.Value)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        if (targetClientId == Guid.Empty)
        {
            return BadRequest(new { message = "No valid client found for purchase register ingestion." });
        }

        string fileContent = string.Empty;
        string fileName = file?.FileName ?? "purchase_register.csv";

        if (file != null && file.Length > 0)
        {
            using var reader = new StreamReader(file.OpenReadStream());
            fileContent = await reader.ReadToEndAsync();
        }
        else
        {
            using var reader = new StreamReader(Request.Body);
            fileContent = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(fileContent))
        {
            return BadRequest(new { message = "Empty purchase register file or payload provided." });
        }

        var parsedRecords = _purchaseParser.Parse(fileContent, fileName);
        if (!parsedRecords.Any())
        {
            return BadRequest(new { message = "Could not parse any valid purchase records from the file." });
        }

        int addedCount = 0;
        int updatedCount = 0;
        decimal totalTaxable = 0m;
        decimal totalTax = 0m;

        var existingInvoices = await _db.Invoices
            .Where(i => i.ClientId == targetClientId)
            .ToListAsync();

        foreach (var rec in parsedRecords)
        {
            totalTaxable += rec.TaxableValue;
            totalTax += rec.TotalTax;

            string normInum = Normalize(rec.InvoiceNumber);
            string normGstin = Normalize(rec.VendorGstin);

            var existing = existingInvoices.FirstOrDefault(i =>
                Normalize(i.InvoiceNumber) == normInum &&
                (string.IsNullOrEmpty(normGstin) || Normalize(i.VendorGstin) == normGstin));

            if (existing != null)
            {
                existing.VendorName = !string.IsNullOrEmpty(rec.VendorName) ? rec.VendorName : existing.VendorName;
                if (!string.IsNullOrEmpty(rec.VendorPhone)) existing.VendorPhone = rec.VendorPhone;
                existing.TaxableValue = rec.TaxableValue;
                existing.CgstAmount = rec.CgstAmount;
                existing.SgstAmount = rec.SgstAmount;
                existing.IgstAmount = rec.IgstAmount;
                existing.TotalAmount = rec.TotalAmount;
                existing.InvoiceDate = rec.InvoiceDate;
                updatedCount++;
            }
            else
            {
                var newInv = new Invoice
                {
                    ClientId = targetClientId,
                    VendorGstin = rec.VendorGstin,
                    VendorName = !string.IsNullOrEmpty(rec.VendorName) ? rec.VendorName : "Unknown Vendor",
                    VendorPhone = !string.IsNullOrEmpty(rec.VendorPhone) ? rec.VendorPhone : "+919800000000",
                    InvoiceNumber = rec.InvoiceNumber,
                    InvoiceDate = rec.InvoiceDate,
                    TaxableValue = rec.TaxableValue,
                    CgstAmount = rec.CgstAmount,
                    SgstAmount = rec.SgstAmount,
                    IgstAmount = rec.IgstAmount,
                    TotalAmount = rec.TotalAmount,
                    ReconStatus = ReconStatus.NOT_IN_2B,
                    BlockedItc = rec.TotalTax
                };
                _db.Invoices.Add(newInv);
                existingInvoices.Add(newInv);
                addedCount++;
            }
        }

        // Record Audit Log
        _db.AuditLogs.Add(new AuditLog
        {
            ClientId = targetClientId,
            Action = "PURCHASE_REGISTER_INGESTED",
            Details = $"Ingested {fileName}: {parsedRecords.Count} purchase records processed ({addedCount} new, {updatedCount} updated). Total Tax Claimed: ₹{totalTax:N2}.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        return Ok(new
        {
            fileName,
            totalRecords = parsedRecords.Count,
            addedCount,
            updatedCount,
            totalTaxable,
            totalTaxClaimed = totalTax,
            message = $"Successfully ingested {parsedRecords.Count} purchase records into client books ({addedCount} created, {updatedCount} updated)."
        });
    }

    [HttpPost("batch-reconcile")]
    public IActionResult BatchReconcile([FromBody] List<BatchReconItem> items)
    {
        var results = items.Select(item =>
        {
            var outcome = _reconEngine.Evaluate(item.BookTaxable, item.BookTax, item.PortalTaxable, item.PortalTax);
            return new
            {
                invoiceNumber = item.InvoiceNumber,
                vendorGstin = item.VendorGstin,
                status = outcome.Status.ToString(),
                blockedItc = outcome.BlockedItc,
                notes = outcome.Notes
            };
        }).ToList();

        decimal totalBlocked = results.Sum(r => r.blockedItc);
        int matchedCount = results.Count(r => r.status == "MATCHED");
        int mismatchedCount = results.Count(r => r.status != "MATCHED");

        return Ok(new
        {
            totalProcessed = items.Count,
            matchedCount,
            mismatchedCount,
            totalBlockedItc = totalBlocked,
            items = results
        });
    }

    [HttpPost("upload-2b")]
    public async Task<IActionResult> Upload2BStatement([FromQuery] Guid? clientId, IFormFile? file)
    {
        // Resolve Target Client scoped to CA firm
        var firmId = User.GetFirmId();
        var targetClientId = clientId ?? await _db.Clients
            .Where(c => !firmId.HasValue || c.FirmId == firmId.Value)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        if (targetClientId == Guid.Empty)
        {
            return BadRequest(new { message = "No valid client found for reconciliation." });
        }

        string fileContent = string.Empty;
        string fileName = file?.FileName ?? "statement.json";

        if (file != null && file.Length > 0)
        {
            using var reader = new StreamReader(file.OpenReadStream());
            fileContent = await reader.ReadToEndAsync();
        }
        else
        {
            // Read raw body if sent as text/json
            using var reader = new StreamReader(Request.Body);
            fileContent = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(fileContent))
        {
            return BadRequest(new { message = "Empty statement file or payload provided." });
        }

        // Parse Portal Invoices
        var portalInvoices = _parser.Parse(fileContent, fileName);
        if (!portalInvoices.Any())
        {
            return BadRequest(new { message = "Could not parse any valid B2B invoices from the provided GSTR-2B statement." });
        }

        // Fetch client's book invoices
        var bookInvoices = await _db.Invoices
            .Where(i => i.ClientId == targetClientId)
            .ToListAsync();

        int matchedCount = 0;
        int mismatchedCount = 0;
        decimal totalEligible = 0m;
        decimal totalBlocked = 0m;

        // Perform Section 16(2)(aa) Cross-Matching
        foreach (var bookInv in bookInvoices)
        {
            string normBookNum = Normalize(bookInv.InvoiceNumber);
            string normBookGstin = Normalize(bookInv.VendorGstin);

            // Find matching portal invoice
            var matchedPortal = portalInvoices.FirstOrDefault(p =>
                (Normalize(p.InvoiceNumber) == normBookNum && Normalize(p.VendorGstin) == normBookGstin) ||
                Normalize(p.InvoiceNumber) == normBookNum ||
                (Normalize(p.VendorGstin) == normBookGstin && Math.Abs(p.TotalTax - bookInv.TotalTax) <= 1.00m)
            );

            ReconResult outcome;
            if (matchedPortal != null)
            {
                outcome = _reconEngine.Evaluate(
                    bookInv.TaxableValue,
                    bookInv.TotalTax,
                    matchedPortal.TaxableValue,
                    matchedPortal.TotalTax
                );
            }
            else
            {
                outcome = _reconEngine.Evaluate(
                    bookInv.TaxableValue,
                    bookInv.TotalTax,
                    null,
                    null
                );
            }

            bookInv.ReconStatus = outcome.Status;
            bookInv.BlockedItc = outcome.BlockedItc;

            if (outcome.Status == ReconStatus.MATCHED)
            {
                matchedCount++;
                totalEligible += bookInv.TotalTax;
            }
            else
            {
                mismatchedCount++;
                totalBlocked += outcome.BlockedItc;
                totalEligible += Math.Max(0m, bookInv.TotalTax - outcome.BlockedItc);

                // Upsert discrepancy record
                var existingDisc = await _db.Discrepancies
                    .FirstOrDefaultAsync(d => d.InvoiceId == bookInv.Id);

                if (existingDisc == null)
                {
                    _db.Discrepancies.Add(new Discrepancy
                    {
                        InvoiceId = bookInv.Id,
                        ClientId = targetClientId,
                        MismatchType = outcome.Status,
                        BlockedItc = outcome.BlockedItc,
                        Notes = outcome.Notes,
                        NoticeStatus = NoticeStatus.PENDING,
                        DetectedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    existingDisc.MismatchType = outcome.Status;
                    existingDisc.BlockedItc = outcome.BlockedItc;
                    existingDisc.Notes = outcome.Notes;
                }
            }
        }

        // Record Statutory Audit Trail Entry
        _db.AuditLogs.Add(new AuditLog
        {
            ClientId = targetClientId,
            Action = "GSTR-2B_STATEMENT_INGESTED",
            Details = $"Ingested {fileName}: {portalInvoices.Count} portal invoices processed. {matchedCount} matched, {mismatchedCount} discrepancies detected. ₹{totalBlocked:N2} ITC blocked.",
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        decimal totalAudited = totalEligible + totalBlocked;
        decimal complianceRate = totalAudited > 0 ? Math.Round((totalEligible / totalAudited) * 100m, 1) : 100m;

        // Formatted result invoices
        var resultInvoices = bookInvoices.Select(i => new
        {
            id = i.Id.ToString(),
            vendorName = i.VendorName,
            vendorGstin = i.VendorGstin,
            vendorPhone = i.VendorPhone,
            invoiceNumber = i.InvoiceNumber,
            invoiceDate = i.InvoiceDate.ToString("dd-MMM-yyyy"),
            taxableValue = i.TaxableValue,
            booksTax = i.TotalTax,
            portalTax = i.ReconStatus == ReconStatus.MATCHED ? $"₹{i.TotalTax:N2}" : (i.ReconStatus == ReconStatus.RATE_MISMATCH ? $"₹{(i.TotalTax - i.BlockedItc):N2}" : "0.00 (Missing)"),
            status = i.ReconStatus.ToString(),
            blockedItc = i.BlockedItc,
            notes = i.ReconStatus == ReconStatus.MATCHED
                ? "Reconciled with 100% eligibility. Fully matched with official GSTR-2B portal records."
                : (i.ReconStatus == ReconStatus.NOT_IN_2B
                    ? "Vendor did not file GSTR-1 for period. Complete ITC blocked under Section 16(2)(aa)."
                    : $"Variance detected: ₹{i.BlockedItc:N2} blocked.")
        }).ToList();

        return Ok(new
        {
            fileName,
            portalInvoicesCount = portalInvoices.Count,
            totalInvoices = bookInvoices.Count,
            matchedCount,
            mismatchedCount,
            totalAuditedItc = totalAudited,
            eligibleItc = totalEligible,
            blockedItc = totalBlocked,
            complianceRate = $"{complianceRate}%",
            invoices = resultInvoices
        });
    }

    [HttpPost("dispatch-all-notices")]
    public async Task<IActionResult> DispatchAllNotices([FromQuery] Guid? clientId)
    {
        var firmId = User.GetFirmId();
        var targetClientId = clientId ?? await _db.Clients
            .Where(c => !firmId.HasValue || c.FirmId == firmId.Value)
            .Select(c => c.Id)
            .FirstOrDefaultAsync();

        if (targetClientId == Guid.Empty)
        {
            return BadRequest(new { message = "No valid client found." });
        }

        var client = await _db.Clients.FindAsync(targetClientId);
        var discrepancies = await _db.Discrepancies
            .Where(d => d.ClientId == targetClientId && d.NoticeStatus != NoticeStatus.RESOLVED)
            .ToListAsync();

        var invoiceIds = discrepancies.Select(d => d.InvoiceId).ToList();
        var invoices = await _db.Invoices
            .Where(i => invoiceIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id);

        int dispatchedCount = 0;
        var notices = new List<object>();

        foreach (var disc in discrepancies)
        {
            if (invoices.TryGetValue(disc.InvoiceId, out var inv))
            {
                disc.NoticeStatus = NoticeStatus.SENT;
                dispatchedCount++;

                var noticeSummary = _noticeService.GenerateStatutoryNoticeSummary(
                    inv.VendorName,
                    inv.VendorGstin,
                    inv.InvoiceNumber,
                    disc.BlockedItc,
                    client?.LegalName ?? "Our Client Firm"
                );

                string noticeText = _noticeService.GenerateDeficiencyNoticeText(
                    inv.VendorName,
                    inv.InvoiceNumber,
                    disc.BlockedItc,
                    client?.LegalName ?? "Our Client Firm"
                );

                notices.Add(new
                {
                    invoiceId = inv.Id,
                    vendorName = inv.VendorName,
                    vendorPhone = inv.VendorPhone,
                    invoiceNumber = inv.InvoiceNumber,
                    blockedItc = disc.BlockedItc,
                    noticeText = noticeText,
                    noticeSummary = noticeSummary,
                    status = "READY_FOR_DISPATCH"
                });
            }
        }

        if (dispatchedCount > 0)
        {
            _db.AuditLogs.Add(new AuditLog
            {
                ClientId = targetClientId,
                Action = "BATCH_STATUTORY_NOTICES_GENERATED",
                Details = $"Bulk Section 16(2)(aa) deficiency notices compiled for {dispatchedCount} non-compliant vendors (PDF/Email export).",
                CreatedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            dispatchedCount,
            notices
        });
    }

    private static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        return Regex.Replace(input, @"[\s\-_/\\,]", "").ToUpperInvariant();
    }
}

public record BatchReconItem(
    string InvoiceNumber,
    string VendorGstin,
    decimal BookTaxable,
    decimal BookTax,
    decimal? PortalTaxable,
    decimal? PortalTax
);
