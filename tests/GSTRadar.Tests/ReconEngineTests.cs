using Xunit;
using GSTRadar.Api.Services;
using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Tests;

public class ReconEngineTests
{
    private readonly IReconEngine _engine = new ReconEngine();

    [Fact]
    public void ExactMatch_ShouldReturnMatched_AndZeroBlockedItc()
    {
        // Arrange
        decimal bookTaxable = 100000.00m;
        decimal bookTax = 18000.00m;
        decimal portalTaxable = 100000.00m;
        decimal portalTax = 18000.00m;

        // Act
        var result = _engine.Evaluate(bookTaxable, bookTax, portalTaxable, portalTax);

        // Assert
        Assert.Equal(ReconStatus.MATCHED, result.Status);
        Assert.Equal(0.00m, result.BlockedItc);
        Assert.Contains("Reconciled with 100% eligibility", result.Notes);
    }

    [Theory]
    [InlineData(18000.00, 18000.80)] // +₹0.80 rounding diff within ₹1.00 tolerance
    [InlineData(18000.00, 17999.20)] // -₹0.80 rounding diff within ₹1.00 tolerance
    [InlineData(18000.00, 18001.00)] // Exactly ₹1.00 permissible boundary
    public void PermissibleRoundingVariance_WithinOneRupeeTolerance_ShouldReturnMatched(decimal bookTax, decimal portalTax)
    {
        // Arrange
        decimal bookTaxable = 100000.00m;
        decimal portalTaxable = 100000.00m;

        // Act
        var result = _engine.Evaluate(bookTaxable, bookTax, portalTaxable, portalTax);

        // Assert
        Assert.Equal(ReconStatus.MATCHED, result.Status);
        Assert.Equal(0.00m, result.BlockedItc);
    }

    [Fact]
    public void RateMismatch_ExceedingOneRupeeTolerance_ShouldReturnRateMismatch_AndBlockVariance()
    {
        // Arrange: Books calculate 18% (18,000) vs Portal 12% (12,000)
        decimal bookTaxable = 100000.00m;
        decimal bookTax = 18000.00m;
        decimal portalTaxable = 100000.00m;
        decimal portalTax = 12000.00m;

        // Act
        var result = _engine.Evaluate(bookTaxable, bookTax, portalTaxable, portalTax);

        // Assert
        Assert.Equal(ReconStatus.RATE_MISMATCH, result.Status);
        Assert.Equal(6000.00m, result.BlockedItc);
        Assert.Contains("Variance detected", result.Notes);
    }

    [Fact]
    public void MissingIn2B_WhenVendorFailsToFulfillGstr1_ShouldBlock100PercentItc()
    {
        // Arrange: Invoice in Books, completely missing in 2B portal
        decimal bookTaxable = 245000.00m;
        decimal bookTax = 44100.00m;

        // Act
        var result = _engine.Evaluate(bookTaxable, bookTax, null, null);

        // Assert
        Assert.Equal(ReconStatus.NOT_IN_2B, result.Status);
        Assert.Equal(44100.00m, result.BlockedItc);
        Assert.Contains("Section 16(2)(aa) CGST Act", result.Notes);
    }
}
