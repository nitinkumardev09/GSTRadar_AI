using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GSTRadar.Api.Services;

public class Gstr2bPortalInvoice
{
    public string VendorGstin { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime? InvoiceDate { get; set; }
    public decimal TaxableValue { get; set; }
    public decimal CgstAmount { get; set; }
    public decimal SgstAmount { get; set; }
    public decimal IgstAmount { get; set; }
    public decimal TotalTax => CgstAmount + SgstAmount + IgstAmount;
    public decimal TotalAmount { get; set; }
}

public interface IGstr2bParserService
{
    List<Gstr2bPortalInvoice> Parse(string content, string fileName);
}

public class Gstr2bParserService : IGstr2bParserService
{
    public List<Gstr2bPortalInvoice> Parse(string content, string fileName)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new List<Gstr2bPortalInvoice>();
        }

        string trimmed = content.Trim();
        if (fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) || (!trimmed.StartsWith("{") && !trimmed.StartsWith("[")))
        {
            return ParseCsv(content);
        }

        return ParseJson(trimmed);
    }

    public List<Gstr2bPortalInvoice> ParseJson(string json)
    {
        var results = new List<Gstr2bPortalInvoice>();

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Check if flat array of invoices
            if (root.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in root.EnumerateArray())
                {
                    results.Add(ParseFlatInvoiceElement(el));
                }
                return results;
            }

            // Check official GSTN GSTR-2B structure
            JsonElement b2bArray;
            bool foundB2b = false;

            if (root.TryGetProperty("data", out var dataEl) && dataEl.TryGetProperty("b2b", out b2bArray))
            {
                foundB2b = true;
            }
            else if (root.TryGetProperty("b2b", out b2bArray))
            {
                foundB2b = true;
            }

            if (foundB2b && b2bArray.ValueKind == JsonValueKind.Array)
            {
                foreach (var supplier in b2bArray.EnumerateArray())
                {
                    string ctin = GetStringProperty(supplier, "ctin");
                    string trdnm = GetStringProperty(supplier, "trdnm");
                    if (string.IsNullOrEmpty(trdnm)) trdnm = GetStringProperty(supplier, "lgnm");

                    if (supplier.TryGetProperty("inv", out var invArray) && invArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var inv in invArray.EnumerateArray())
                        {
                            string inum = GetStringProperty(inv, "inum");
                            string dtStr = GetStringProperty(inv, "dt");
                            decimal val = GetDecimalProperty(inv, "val");

                            decimal taxable = 0;
                            decimal cgst = 0;
                            decimal sgst = 0;
                            decimal igst = 0;

                            if (inv.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var itm in items.EnumerateArray())
                                {
                                    taxable += GetDecimalProperty(itm, "txval");
                                    cgst += GetDecimalProperty(itm, "camt");
                                    sgst += GetDecimalProperty(itm, "samt");
                                    igst += GetDecimalProperty(itm, "iamt");
                                }
                            }

                            results.Add(new Gstr2bPortalInvoice
                            {
                                VendorGstin = ctin,
                                VendorName = trdnm,
                                InvoiceNumber = inum,
                                InvoiceDate = ParseDate(dtStr),
                                TaxableValue = taxable > 0 ? taxable : val,
                                CgstAmount = cgst,
                                SgstAmount = sgst,
                                IgstAmount = igst,
                                TotalAmount = val > 0 ? val : (taxable + cgst + sgst + igst)
                            });
                        }
                    }
                }
                return results;
            }

            // Fallback: search for any "invoices" property
            if (root.TryGetProperty("invoices", out var genericInvs) && genericInvs.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in genericInvs.EnumerateArray())
                {
                    results.Add(ParseFlatInvoiceElement(el));
                }
            }
        }
        catch
        {
            // If JSON parsing fails, return whatever was collected
        }

        return results;
    }

    private Gstr2bPortalInvoice ParseFlatInvoiceElement(JsonElement el)
    {
        string gstin = GetStringProperty(el, "vendorGstin", "ctin", "gstin");
        string vName = GetStringProperty(el, "vendorName", "trdnm", "supplierName");
        string inum = GetStringProperty(el, "invoiceNumber", "inum", "invoiceNo");
        string dtStr = GetStringProperty(el, "invoiceDate", "dt", "date");
        decimal taxable = GetDecimalProperty(el, "taxableValue", "txval", "taxableAmount");
        decimal tax = GetDecimalProperty(el, "totalTax", "taxAmount", "tax");
        decimal cgst = GetDecimalProperty(el, "cgstAmount", "camt", "cgst");
        decimal sgst = GetDecimalProperty(el, "sgstAmount", "samt", "sgst");
        decimal igst = GetDecimalProperty(el, "igstAmount", "iamt", "igst");
        decimal val = GetDecimalProperty(el, "totalAmount", "val", "invoiceValue");

        if (tax > 0 && cgst == 0 && sgst == 0 && igst == 0)
        {
            cgst = Math.Round(tax / 2m, 2);
            sgst = tax - cgst;
        }

        return new Gstr2bPortalInvoice
        {
            VendorGstin = gstin,
            VendorName = vName,
            InvoiceNumber = inum,
            InvoiceDate = ParseDate(dtStr),
            TaxableValue = taxable,
            CgstAmount = cgst,
            SgstAmount = sgst,
            IgstAmount = igst,
            TotalAmount = val > 0 ? val : (taxable + tax)
        };
    }

    public List<Gstr2bPortalInvoice> ParseCsv(string csv)
    {
        var results = new List<Gstr2bPortalInvoice>();
        var lines = csv.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length <= 1) return results;

        // Parse header
        var header = ParseCsvLine(lines[0]);
        int gstinIdx = -1, nameIdx = -1, inumIdx = -1, dateIdx = -1, taxableIdx = -1, taxIdx = -1, cgstIdx = -1, sgstIdx = -1, igstIdx = -1;

        for (int i = 0; i < header.Count; i++)
        {
            string col = header[i].ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("/", "");
            if (col.Contains("gstin") || col.Contains("ctin")) gstinIdx = i;
            else if (col.Contains("trade") || col.Contains("legal") || col.Contains("supplier") || col.Contains("vendor")) nameIdx = i;
            else if (col.Contains("invoicenumber") || col.Contains("invoiceno") || col.Contains("inum")) inumIdx = i;
            else if (col.Contains("invoicedate") || col.Contains("invdate") || col.Contains("date") || col == "dt") dateIdx = i;
            else if (col.Contains("taxablevalue") || col.Contains("taxable") || col.Contains("txval")) taxableIdx = i;
            else if (col.Contains("totaltax") || col.Contains("taxamount")) taxIdx = i;
            else if (col.Contains("centraltax") || col.Contains("cgst") || col.Contains("camt")) cgstIdx = i;
            else if (col.Contains("statetax") || col.Contains("sgst") || col.Contains("samt") || col.Contains("state")) sgstIdx = i;
            else if (col.Contains("integrated") || col.Contains("igst") || col.Contains("iamt")) igstIdx = i;
        }

        for (int r = 1; r < lines.Length; r++)
        {
            var cols = ParseCsvLine(lines[r]);
            if (cols.Count == 0) continue;

            string gstin = gstinIdx >= 0 && gstinIdx < cols.Count ? cols[gstinIdx].Trim() : "";
            string name = nameIdx >= 0 && nameIdx < cols.Count ? cols[nameIdx].Trim() : "";
            string inum = inumIdx >= 0 && inumIdx < cols.Count ? cols[inumIdx].Trim() : "";
            string dtStr = dateIdx >= 0 && dateIdx < cols.Count ? cols[dateIdx].Trim() : "";
            
            decimal taxable = taxableIdx >= 0 && taxableIdx < cols.Count ? ParseDecimal(cols[taxableIdx]) : 0;
            decimal cgst = cgstIdx >= 0 && cgstIdx < cols.Count ? ParseDecimal(cols[cgstIdx]) : 0;
            decimal sgst = sgstIdx >= 0 && sgstIdx < cols.Count ? ParseDecimal(cols[sgstIdx]) : 0;
            decimal igst = igstIdx >= 0 && igstIdx < cols.Count ? ParseDecimal(cols[igstIdx]) : 0;
            decimal totalTax = taxIdx >= 0 && taxIdx < cols.Count ? ParseDecimal(cols[taxIdx]) : (cgst + sgst + igst);

            if (totalTax > 0 && cgst == 0 && sgst == 0 && igst == 0)
            {
                cgst = Math.Round(totalTax / 2m, 2);
                sgst = totalTax - cgst;
            }

            if (!string.IsNullOrEmpty(inum) || !string.IsNullOrEmpty(gstin))
            {
                results.Add(new Gstr2bPortalInvoice
                {
                    VendorGstin = gstin,
                    VendorName = name,
                    InvoiceNumber = inum,
                    InvoiceDate = ParseDate(dtStr),
                    TaxableValue = taxable,
                    CgstAmount = cgst,
                    SgstAmount = sgst,
                    IgstAmount = igst,
                    TotalAmount = taxable + totalTax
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
        string[] formats = { "dd-MM-yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "d-M-yyyy", "dd-MMM-yyyy" };
        if (DateTime.TryParseExact(dtStr.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
        }
        if (DateTime.TryParse(dtStr.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtParsed))
        {
            return DateTime.SpecifyKind(dtParsed, DateTimeKind.Utc);
        }
        return null;
    }
}
