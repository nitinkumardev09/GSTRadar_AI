using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Api.Services;

public class ReconResult
{
    public ReconStatus Status { get; set; } = ReconStatus.NOT_IN_2B;
    public decimal BlockedItc { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public interface IReconEngine
{
    ReconResult Evaluate(decimal bookTaxable, decimal bookTax, decimal? portalTaxable, decimal? portalTax, decimal tolerance = 1.00m);
}

public class ReconEngine : IReconEngine
{
    public ReconResult Evaluate(decimal bookTaxable, decimal bookTax, decimal? portalTaxable, decimal? portalTax, decimal tolerance = 1.00m)
    {
        // Rule 1: Invoice completely missing in vendor's GSTR-1 / buyer's GSTR-2B
        if (!portalTaxable.HasValue || !portalTax.HasValue)
        {
            return new ReconResult
            {
                Status = ReconStatus.NOT_IN_2B,
                BlockedItc = bookTax,
                Notes = "Invoice missing in GSTR-2B. Vendor failed to file GSTR-1. Complete ITC blocked under Section 16(2)(aa) CGST Act."
            };
        }

        decimal taxDiff = Math.Abs(bookTax - portalTax.Value);
        decimal taxableDiff = Math.Abs(bookTaxable - portalTaxable.Value);

        // Rule 2: Reconciled within statutory tolerance (rounding variances <= ₹1.00)
        if (taxDiff <= tolerance && taxableDiff <= tolerance)
        {
            return new ReconResult
            {
                Status = ReconStatus.MATCHED,
                BlockedItc = 0.00m,
                Notes = "Reconciled with 100% eligibility. Fully matched with official GSTR-2B portal records."
            };
        }

        // Rule 3: Rate or Math Mismatch
        return new ReconResult
        {
            Status = ReconStatus.RATE_MISMATCH,
            BlockedItc = taxDiff,
            Notes = $"Variance detected: Books calculate ₹{bookTax:N2} vs Portal ₹{portalTax.Value:N2}. Variance of ₹{taxDiff:N2} blocked."
        };
    }
}
