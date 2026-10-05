namespace GSTRadar.Api.Services;

public interface INoticeService
{
    string GenerateDeficiencyNoticeText(string vendorName, string invoiceNumber, decimal blockedItc, string firmName = "Sharma & Associates (CA)");
    object GenerateStatutoryNoticeSummary(string vendorName, string vendorGstin, string invoiceNumber, decimal blockedItc, string clientName);
}

public class NoticeService : INoticeService
{
    public string GenerateDeficiencyNoticeText(string vendorName, string invoiceNumber, decimal blockedItc, string firmName = "Sharma & Associates (CA)")
    {
        return $"FORMAL STATUTORY NOTICE UNDER SECTION 16(2)(aa) OF CGST ACT 2017 & RULE 36(4)\n\n" +
               $"To: M/s {vendorName}\n\n" +
               $"Please be advised that your Invoice #{invoiceNumber} has NOT been communicated in Form GSTR-2B. " +
               $"Consequently, Input Tax Credit of ₹{blockedItc:N2} has been legally blocked under Section 16(2)(aa).\n\n" +
               $"You are hereby requested to rectify this discrepancy immediately by filing or amending your Form GSTR-1 return within 7 days.\n\n" +
               $"Dispatched by: {firmName}.";
    }

    public object GenerateStatutoryNoticeSummary(string vendorName, string vendorGstin, string invoiceNumber, decimal blockedItc, string clientName)
    {
        return new
        {
            statutoryRule = "Section 16(2)(aa) CGST Act 2017 & Rule 36(4)",
            vendorName,
            vendorGstin,
            invoiceNumber,
            blockedItc,
            clientName,
            demandType = "GSTR-1 Rectification Demand Notice (Printable PDF / Email)",
            complianceStandard = "DPDP Act 2023 Certified • Zero Cloud Egress"
        };
    }
}
