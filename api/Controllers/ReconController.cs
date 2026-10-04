using Microsoft.AspNetCore.Mvc;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReconController : ControllerBase
{
    private readonly IReconEngine _reconEngine;

    public ReconController(IReconEngine reconEngine)
    {
        _reconEngine = reconEngine;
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
}

public record BatchReconItem(
    string InvoiceNumber,
    string VendorGstin,
    decimal BookTaxable,
    decimal BookTax,
    decimal? PortalTaxable,
    decimal? PortalTax
);
