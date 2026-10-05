using GSTRadar.Api.Services;
using Xunit;

namespace GSTRadar.Tests;

public class PurchaseRegisterParserTests
{
    private readonly PurchaseRegisterParserService _parser;

    public PurchaseRegisterParserTests()
    {
        _parser = new PurchaseRegisterParserService();
    }

    [Fact]
    public void ParseCsv_TallyPrimeFormat_ShouldExtractRecordsAccurately()
    {
        // Arrange
        string csv = @"Date,Particulars,Voucher No.,GSTIN/UIN,Taxable Value,Central Tax,State Tax,Integrated Tax,Total Amount
15-09-2026,Bharat Heavy Electricals Ltd,BHEL/INV/1001,07AAACB0001B1Z2,500000.00,0.00,0.00,90000.00,590000.00
18-09-2026,National Cables & Wires,NCW/982,07AAACN5544N1Z9,120000.00,10800.00,10800.00,0.00,141600.00";

        // Act
        var results = _parser.Parse(csv, "tally_purchase_register.csv");

        // Assert
        Assert.Equal(2, results.Count);

        var first = results[0];
        Assert.Equal("BHEL/INV/1001", first.InvoiceNumber);
        Assert.Equal("07AAACB0001B1Z2", first.VendorGstin);
        Assert.Equal("Bharat Heavy Electricals Ltd", first.VendorName);
        Assert.Equal(500000.00m, first.TaxableValue);
        Assert.Equal(90000.00m, first.IgstAmount);
        Assert.Equal(90000.00m, first.TotalTax);
        Assert.Equal(590000.00m, first.TotalAmount);

        var second = results[1];
        Assert.Equal("NCW/982", second.InvoiceNumber);
        Assert.Equal(10800.00m, second.CgstAmount);
        Assert.Equal(10800.00m, second.SgstAmount);
        Assert.Equal(21600.00m, second.TotalTax);
    }

    [Fact]
    public void ParseJson_JsonPayload_ShouldExtractRecords()
    {
        // Arrange
        string json = @"[
          {
            ""vendorGstin"": ""27AAPFU0939F1ZV"",
            ""vendorName"": ""Tata Steel Trading"",
            ""vendorPhone"": ""+919876500000"",
            ""invoiceNumber"": ""TST-2026-09"",
            ""invoiceDate"": ""2026-09-25"",
            ""taxableValue"": 150000.00,
            ""cgstAmount"": 13500.00,
            ""sgstAmount"": 13500.00,
            ""igstAmount"": 0.00,
            ""totalAmount"": 177000.00
          }
        ]";

        // Act
        var results = _parser.Parse(json, "books.json");

        // Assert
        Assert.Single(results);
        var rec = results[0];
        Assert.Equal("TST-2026-09", rec.InvoiceNumber);
        Assert.Equal("27AAPFU0939F1ZV", rec.VendorGstin);
        Assert.Equal("Tata Steel Trading", rec.VendorName);
        Assert.Equal("+919876500000", rec.VendorPhone);
        Assert.Equal(27000.00m, rec.TotalTax);
    }

    [Fact]
    public void ParseCsv_FormattedCurrency_ShouldStripSymbols()
    {
        // Arrange
        string csv = @"Bill No,Supplier Name,GSTIN,Taxable Amount,Total Tax
INV-999,Modern Plastics,07AAACM9999M1Z1,""₹1,00,000.00"",""₹18,000.00""";

        // Act
        var results = _parser.Parse(csv, "custom_erp.csv");

        // Assert
        Assert.Single(results);
        Assert.Equal(100000.00m, results[0].TaxableValue);
        Assert.Equal(18000.00m, results[0].TotalTax);
    }
}
