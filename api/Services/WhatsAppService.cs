namespace GSTRadar.Api.Services;

public interface IWhatsAppService
{
    string GenerateDeficiencyNoticeUrl(string vendorPhone, string vendorName, string invoiceNumber, decimal blockedItc, string firmName = "Sharma & Associates (CA)");
}

public class WhatsAppService : IWhatsAppService
{
    public string GenerateDeficiencyNoticeUrl(string vendorPhone, string vendorName, string invoiceNumber, decimal blockedItc, string firmName = "Sharma & Associates (CA)")
    {
        string rawDigits = new string(vendorPhone.Where(char.IsDigit).ToArray());
        string formattedPhone = rawDigits.StartsWith("91") ? rawDigits : $"91{rawDigits}";

        string message = 
            $"Namaste {vendorName},\n\n" +
            $"Yeh statutory compliance notice {firmName} ki taraf se hai under Section 16(2)(aa) CGST Act 2017.\n\n" +
            $"Aapka Invoice #{invoiceNumber} monthly GSTR-2B statement me show nahi ho raha hai, jiski wajah se humara " +
            $"₹{blockedItc:N2} ka Input Tax Credit (ITC) block ho gaya hai.\n\n" +
            $"Kripya apna GSTR-1 return turant file/rectify karein taaki commercial penalty aur payment hold se bacha ja sake.\n\n" +
            $"Dhanyawad.";

        return $"https://wa.me/{formattedPhone}?text={Uri.EscapeDataString(message)}";
    }
}
