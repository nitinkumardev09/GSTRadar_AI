using Microsoft.AspNetCore.Mvc;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IReconEngine _reconEngine;
    private readonly IWhatsAppService _whatsAppService;

    public InvoicesController(IReconEngine reconEngine, IWhatsAppService whatsAppService)
    {
        _reconEngine = reconEngine;
        _whatsAppService = whatsAppService;
    }

    [HttpPost("reconcile-scan")]
    public IActionResult ReconcileScan([FromBody] ScanReconRequest req)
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

        return Ok(new
        {
            status = outcome.Status.ToString(),
            blockedItc = outcome.BlockedItc,
            notes = outcome.Notes,
            whatsappUrl = waUrl
        });
    }

    [HttpGet("sample-discrepancies")]
    public IActionResult GetSampleDiscrepancies()
    {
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
            },
            new {
                id = "inv-102",
                vendorName = "Shree Balaji Logistics",
                vendorGstin = "06BBBCL5678K1Z2",
                vendorPhone = "9812345678",
                invoiceNumber = "SBL/9921",
                invoiceDate = "2026-09-20",
                taxableValue = 180000m,
                taxAmount = 21600m,
                reconStatus = "RATE_MISMATCH",
                blockedItc = 5400m,
                notes = "Rate mismatch: Books charged 18% vs Portal 12%. Variance ₹5,400 blocked."
            },
            new {
                id = "inv-103",
                vendorName = "Kaveri Polymers Ltd",
                vendorGstin = "08CCCCM9012N1Z4",
                vendorPhone = "9988776655",
                invoiceNumber = "KPL/OCT/014",
                invoiceDate = "2026-09-22",
                taxableValue = 320000m,
                taxAmount = 57600m,
                reconStatus = "MATCHED",
                blockedItc = 0.00m,
                notes = "100% matched with GSTR-2B portal records. Safe to claim in GSTR-3B."
            }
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
    decimal? PortalTax
);
