using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GSTRadar.Api.Services;

public class ParsedPurchaseRecord
{
    public string VendorGstin { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string VendorPhone { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public decimal TaxableValue { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTax => CgstAmount + SgstAmount + IgstAmount;
    public decimal TotalAmount { get; set; }
}

public interface IPurchaseRegisterParserService
{
    List<ParsedPurchaseRecord> Parse(string content, string fileName);
}

public class PurchaseRegisterParserService : IPurchaseRegisterParserService
{
    public List<ParsedPurchaseRecord> Parse(string content, string fileName)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new List<ParsedPurchaseRecord>();
        }

        string trimmed = content.Trim();
        if (fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || trimmed.StartsWith("[") || trimmed.StartsWith("{"))
        {
            return ParseJson(trimmed);
        }

        return ParseCsv(content);
    }

    public List<ParsedPurchaseRecord> ParseJson(string json)
    {
        var results = new List<ParsedPurchaseRecord>();

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in root.EnumerateArray())
                {
                    results.Add(ParseJsonElement(el));
                }
            }
            else if (root.TryGetProperty("invoices", out var invs) && invs.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in invs.EnumerateArray())
                {
                    results.Add(ParseJsonElement(el));
                }
            }
            else if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in data.EnumerateArray())
                {
                    results.Add(ParseJsonElement(el));
                }
            }
        }
        catch
        {
            // Return any successfully parsed records
        }

        return results.Where(r => !string.IsNullOrEmpty(r.InvoiceNumber) || !string.IsNullOrEmpty(r.VendorGstin)).ToList();
    }

    private ParsedPurchaseRecord ParseJsonElement(JsonElement el)
    {
        string gstin = GetStringProperty(el, "vendorGstin", "gstin", "partyGstin", "supplierGstin", "ctin");
        string name = GetStringProperty(el, "vendorName", "partyName", "supplierName", "particulars", "legalName");
        string phone = GetStringProperty(el, "vendorPhone", "phone", "mobile", "contactPhone", "contact");
        string inum = GetStringProperty(el, "invoiceNumber", "invoiceNo", "billNo", "voucherNo", "inum");
        string dtStr = GetStringProperty(el, "invoiceDate", "billDate", "date", "dt");
        decimal taxable = GetDecimalProperty(el, "taxableValue", "taxableAmount", "taxable", "txval");
        decimal cgst = GetDecimalProperty(el, "cgstAmount", "cgst", "camt");
        decimal sgst = GetDecimalProperty(el, "sgstAmount", "sgst", "samt");
        decimal igst = GetDecimalProperty(el, "igstAmount", "igst", "iamt");
        decimal total = GetDecimalProperty(el, "totalAmount", "total", "invoiceValue", "val");

        decimal totalTax = cgst + sgst + igst;
        if (totalTax == 0)
        {
            decimal genericTax = GetDecimalProperty(el, "taxAmount", "tax", "totalTax");
            if (genericTax > 0)
            {
                cgst = Math.Round(genericTax / 2m, 2);
                sgst = genericTax - cgst;
            }
        }

        return new ParsedPurchaseRecord
        {
            VendorGstin = gstin.Trim().ToUpperInvariant(),
            VendorName = name.Trim(),
            VendorPhone = phone.Trim(),
            InvoiceNumber = inum.Trim(),
            InvoiceDate = ParseDate(dtStr) ?? DateTime.UtcNow,
            TaxableValue = taxable,
            CgstAmount = cgst,
            SgstAmount = sgst,
            IgstAmount = igst,
            TotalAmount = total > 0 ? total : (taxable + cgst + sgst + igst)
        };
    }

    public List<ParsedPurchaseRecord> ParseCsv(string csv)
    {
        var results = new List<ParsedPurchaseRecord>();
        var lines = csv.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1) return results;

        var header = ParseCsvLine(lines[0]);
        int gstinIdx = -1, nameIdx = -1, phoneIdx = -1, inumIdx = -1, dateIdx = -1;
        int taxableIdx = -1, taxIdx = -1, cgstIdx = -1, sgstIdx = -1, igstIdx = -1, totalIdx = -1;

        for (int i = 0; i < header.Count; i++)
        {
            string col = header[i].ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("/", "").Replace(".", "");
            if (col.Contains("gstin") || col.Contains("uin") || col.Contains("ctin")) gstinIdx = i;
            else if (col.Contains("partyname") || col.Contains("particulars") || col.Contains("suppliername") || col.Contains("vendorname")) nameIdx = i;
            else if (col.Contains("phone") || col.Contains("mobile") || col.Contains("contact")) phoneIdx = i;
            else if (col.Contains("invoiceno") || col.Contains("invoicenumber") || col.Contains("voucherno") || col.Contains("billno") || col.Contains("inum")) inumIdx = i;
            else if (col.Contains("invoicedate") || col.Contains("billdate") || col == "date" || col == "dt" || col.EndsWith("date")) dateIdx = i;
            else if (col.Contains("taxablevalue") || col.Contains("taxableamount") || col.Contains("taxable") || col.Contains("assessable")) taxableIdx = i;
            else if (col.Contains("totaltax") || col.Contains("taxamount")) taxIdx = i;
            else if (col.Contains("centraltax") || col.Contains("cgst") || col.Contains("camt")) cgstIdx = i;
            else if (col.Contains("statetax") || col.Contains("sgst") || col.Contains("samt") || (col.Contains("state") && !col.Contains("statement"))) sgstIdx = i;
            else if (col.Contains("integrated") || col.Contains("igst") || col.Contains("iamt")) igstIdx = i;
            else if (col.Contains("totalamount") || col.Contains("invoicevalue") || col.Contains("grandtotal") || col.Contains("netamount")) totalIdx = i;
        }

        for (int r = 1; r < lines.Length; r++)
        {
            var cols = ParseCsvLine(lines[r]);
            if (cols.Count == 0) continue;

            string gstin = gstinIdx >= 0 && gstinIdx < cols.Count ? cols[gstinIdx].Trim().ToUpperInvariant() : "";
            string name = nameIdx >= 0 && nameIdx < cols.Count ? cols[nameIdx].Trim() : "";
            string phone = phoneIdx >= 0 && phoneIdx < cols.Count ? cols[phoneIdx].Trim() : "";
            string inum = inumIdx >= 0 && inumIdx < cols.Count ? cols[inumIdx].Trim() : "";
            string dtStr = dateIdx >= 0 && dateIdx < cols.Count ? cols[dateIdx].Trim() : "";

            decimal taxable = taxableIdx >= 0 && taxableIdx < cols.Count ? ParseDecimal(cols[taxableIdx]) : 0m;
            decimal cgst = cgstIdx >= 0 && cgstIdx < cols.Count ? ParseDecimal(cols[cgstIdx]) : 0m;
            decimal sgst = sgstIdx >= 0 && sgstIdx < cols.Count ? ParseDecimal(cols[sgstIdx]) : 0m;
            decimal igst = igstIdx >= 0 && igstIdx < cols.Count ? ParseDecimal(cols[igstIdx]) : 0m;
            decimal totalTax = taxIdx >= 0 && taxIdx < cols.Count ? ParseDecimal(cols[taxIdx]) : (cgst + sgst + igst);
            decimal totalVal = totalIdx >= 0 && totalIdx < cols.Count ? ParseDecimal(cols[totalIdx]) : 0m;

            if (totalTax > 0 && cgst == 0 && sgst == 0 && igst == 0)
            {
                cgst = Math.Round(totalTax / 2m, 2);
                sgst = totalTax - cgst;
            }

            if (!string.IsNullOrEmpty(inum) || !string.IsNullOrEmpty(gstin))
            {
                results.Add(new ParsedPurchaseRecord
                {
                    VendorGstin = gstin,
                    VendorName = name,
                    VendorPhone = phone,
                    InvoiceNumber = inum,
                    InvoiceDate = ParseDate(dtStr) ?? DateTime.UtcNow,
                    TaxableValue = taxable,
                    CgstAmount = cgst,
                    SgstAmount = sgst,
                    IgstAmount = igst,
                    TotalAmount = totalVal > 0 ? totalVal : (taxable + totalTax)
                });
            }
        }

        return results;
    }

    private List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        var current = new StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        result.Add(current.ToString().Trim());
        return result;
    }

    private string GetStringProperty(JsonElement el, params string[] propertyNames)
    {
        foreach (var p in propertyNames)
        {
            if (el.TryGetProperty(p, out var val))
            {
                return val.GetString() ?? string.Empty;
            }
        }
        return string.Empty;
    }

    private decimal GetDecimalProperty(JsonElement el, params string[] propertyNames)
    {
        foreach (var p in propertyNames)
        {
            if (el.TryGetProperty(p, out var val))
            {
                if (val.ValueKind == JsonValueKind.Number && val.TryGetDecimal(out var dec))
                    return dec;
                if (val.ValueKind == JsonValueKind.String && decimal.TryParse(val.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                    return parsed;
            }
        }
        return 0m;
    }

    private decimal ParseDecimal(string val)
    {
        if (string.IsNullOrWhiteSpace(val)) return 0m;
        string clean = val.Replace("₹", "").Replace(",", "").Trim();
        if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
            return d;
        return 0m;
    }

    private DateTime? ParseDate(string dtStr)
    {
        if (string.IsNullOrWhiteSpace(dtStr)) return null;
        string[] formats = { "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "d-M-yyyy", "dd-MMM-yyyy", "yyyy/MM/dd" };
        if (DateTime.TryParseExact(dtStr.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
        }
        if (DateTime.TryParse(dtStr.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var fallbackDt))
        {
            return DateTime.SpecifyKind(fallbackDt, DateTimeKind.Utc);
        }
        return null;
    }
}
