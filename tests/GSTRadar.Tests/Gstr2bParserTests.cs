using Xunit;
using GSTRadar.Api.Services;

namespace GSTRadar.Tests;

public class Gstr2bParserTests
{
    private readonly IGstr2bParserService _parser = new Gstr2bParserService();

    [Fact]
    public void ParseJson_OfficialGstnStructure_ShouldExtractB2bInvoicesCorrectly()
    {
        // Arrange: Official GSTN B2B schema snippet
        string officialJson = @"
        {
          ""gstin"": ""07AAAAA0000A1Z5"",
          ""fp"": ""092026"",
          ""data"": {
            ""b2b"": [
              {
                ""ctin"": ""07AAACA1234F1Z8"",
                ""trdnm"": ""Apex Industrial Steels"",
                ""inv"": [
                  {
                    ""inum"": ""INV-2024-884"",
                    ""dt"": ""18-09-2026"",
                    ""val"": 289100.00,
                    ""itcavl"": ""Y"",
                    ""items"": [
                      {
                        ""num"": 1,
                        ""txval"": 245000.00,
                        ""rt"": 18.0,
                        ""camt"": 22050.00,
                        ""samt"": 22050.00,
                        ""iamt"": 0.00
                      }
                    ]
                  }
                ]
              }
            ]
          }
        }";

        // Act
        var result = _parser.Parse(officialJson, "gstr2b_sep2026.json");

        // Assert
        Assert.Single(result);
        var inv = result[0];
        Assert.Equal("07AAACA1234F1Z8", inv.VendorGstin);
        Assert.Equal("Apex Industrial Steels", inv.VendorName);
        Assert.Equal("INV-2024-884", inv.InvoiceNumber);
        Assert.Equal(245000.00m, inv.TaxableValue);
        Assert.Equal(22050.00m, inv.CgstAmount);
        Assert.Equal(22050.00m, inv.SgstAmount);
        Assert.Equal(44100.00m, inv.TotalTax);
        Assert.Equal(289100.00m, inv.TotalAmount);
    }

    [Fact]
    public void ParseCsv_PortalSpreadsheet_ShouldExtractColumnsAccurately()
    {
        // Arrange: CSV with statutory column headers
        string csv = @"GSTIN of Supplier,Trade/Legal Name,Invoice Number,Invoice Date,Taxable Value,Central Tax,State Tax,Integrated Tax
08CCCCM9012N1Z4,Kaveri Polymers Ltd,KPL/OCT/014,22-09-2026,320000.00,0.00,0.00,57600.00
06BBBCL5678K1Z2,Shree Balaji Logistics,SBL/9921,20-09-2026,180000.00,8100.00,8100.00,0.00";

        // Act
        var result = _parser.Parse(csv, "portal_download.csv");

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("KPL/OCT/014", result[0].InvoiceNumber);
        Assert.Equal(57600.00m, result[0].TotalTax);
        Assert.Equal("SBL/9921", result[1].InvoiceNumber);
        Assert.Equal(16200.00m, result[1].TotalTax);
    }
}
