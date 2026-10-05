using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GSTRadar.Api.Services;

public interface IEmailService
{
    Task<bool> SendOtpEmailAsync(string toEmail, string otpCode, string purpose, string recipientName = "CA Partner");
    Task<bool> SendClientReportEmailAsync(string toEmail, string clientName, string period, decimal totalItc, decimal eligibleItc, decimal blockedItc, byte[]? pdfAttachmentBytes, string firmName = "Sharma & Associates", string frn = "014529N");
    Task<bool> SendVendorDeficiencyNoticeEmailAsync(string vendorEmail, string vendorName, string invoiceNo, decimal blockedItc, string clientName, string firmName = "Sharma & Associates");
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    private (string host, int port, string user, string pass, string senderEmail, string senderName, bool useSsl, bool devFallback) GetSmtpConfig()
    {
        var section = _config.GetSection("SmtpSettings");
        var host = Environment.GetEnvironmentVariable("SMTP_HOST") ?? section["Host"] ?? "smtp.gmail.com";
        var portStr = Environment.GetEnvironmentVariable("SMTP_PORT") ?? section["Port"] ?? "587";
        int.TryParse(portStr, out var port);
        if (port <= 0) port = 587;

        var user = Environment.GetEnvironmentVariable("SMTP_USERNAME") ?? section["Username"] ?? "";
        var pass = Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? section["Password"] ?? "";
        var senderEmail = Environment.GetEnvironmentVariable("SMTP_SENDER_EMAIL") ?? section["SenderEmail"] ?? "notifications@gstradar.in";
        var senderName = Environment.GetEnvironmentVariable("SMTP_SENDER_NAME") ?? section["SenderName"] ?? "GSTRadar AI - CA Audit Station";
        
        var sslStr = Environment.GetEnvironmentVariable("SMTP_ENABLE_SSL") ?? section["EnableSsl"] ?? "true";
        var useSsl = bool.TryParse(sslStr, out var sslVal) ? sslVal : true;

        var devFallbackStr = section["DevModeFallback"] ?? "true";
        var devFallback = bool.TryParse(devFallbackStr, out var devVal) ? devVal : true;

        return (host, port, user, pass, senderEmail, senderName, useSsl, devFallback);
    }

    private async Task<bool> SendMimeMessageAsync(MimeMessage message)
    {
        var (host, port, user, pass, senderEmail, senderName, useSsl, devFallback) = GetSmtpConfig();

        // If credentials are blank, run in graceful dev fallback mode
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            _logger.LogInformation("SMTP credentials not configured. Dispatching in DEV-FALLBACK mode. Subject: '{Subject}' -> To: {Recipients}", 
                message.Subject, string.Join(", ", message.To));
            return true;
        }

        try
        {
            using var client = new SmtpClient();
            client.Timeout = 15000;

            var secureSocket = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            await client.ConnectAsync(host, port, secureSocket);

            if (!string.IsNullOrWhiteSpace(user))
            {
                await client.AuthenticateAsync(user, pass);
            }

            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            _logger.LogInformation("Email successfully dispatched via SMTP ({Host}:{Port}) to {Recipients}. Subject: {Subject}", 
                host, port, string.Join(", ", message.To), message.Subject);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email via SMTP ({Host}:{Port}). Subject: {Subject}", host, port, message.Subject);
            if (devFallback)
            {
                _logger.LogWarning("DevModeFallback active: marked email as processed despite SMTP transport failure.");
                return true;
            }
            return false;
        }
    }

    public async Task<bool> SendOtpEmailAsync(string toEmail, string otpCode, string purpose, string recipientName = "CA Partner")
    {
        var (_, _, _, _, senderEmail, senderName, _, _) = GetSmtpConfig();

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(senderName, senderEmail));
        message.To.Add(new MailboxAddress(recipientName, toEmail));

        var purposeLabel = purpose.ToUpperInvariant() switch
        {
            "LOGIN" => "CA Station Login Authorization",
            "REGISTER" => "Firm Registration Verification",
            "FORGOT_PASSWORD" => "Station Passcode Reset Request",
            _ => "Statutory One-Time Passcode"
        };

        message.Subject = $"GSTRadar AI - {purposeLabel} (OTP: {otpCode})";

        var builder = new BodyBuilder
        {
            HtmlBody = $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='utf-8'>
  <style>
    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f8fafc; margin: 0; padding: 20px; }}
    .container {{ max-width: 560px; margin: 0 auto; background: #ffffff; border-radius: 12px; border: 1px solid #e2e8f0; overflow: hidden; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.05); }}
    .header {{ background: #0f172a; padding: 24px; text-align: center; color: #ffffff; }}
    .logo-text {{ font-size: 20px; font-weight: 800; letter-spacing: -0.5px; }}
    .badge {{ background: #0f766e; color: #ffffff; font-size: 11px; padding: 3px 8px; border-radius: 4px; font-weight: 700; margin-left: 6px; }}
    .body-content {{ padding: 32px 24px; color: #334155; line-height: 1.5; }}
    .greeting {{ font-size: 16px; font-weight: 700; color: #0f172a; margin-bottom: 12px; }}
    .otp-box {{ background: #f1f5f9; border: 2px dashed #cbd5e1; border-radius: 10px; padding: 18px; text-align: center; margin: 24px 0; }}
    .otp-code {{ font-size: 34px; font-weight: 800; letter-spacing: 8px; color: #0f766e; font-family: monospace; }}
    .otp-note {{ font-size: 12px; color: #64748b; margin-top: 6px; }}
    .statutory-badge {{ display: inline-block; background: #ecfdf5; border: 1px solid #a7f3d0; color: #065f46; font-size: 12px; font-weight: 700; padding: 4px 10px; border-radius: 6px; margin-bottom: 16px; }}
    .footer {{ background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 18px 24px; font-size: 11px; color: #64748b; text-align: center; line-height: 1.4; }}
  </style>
</head>
<body>
  <div class='container'>
    <div class='header'>
      <div class='logo-text'>GSTRadar <span class='badge'>AI</span></div>
      <div style='font-size: 12px; color: #94a3b8; margin-top: 4px;'>National CA Reconciliation Platform • DPDP Act 2023 Certified</div>
    </div>
    <div class='body-content'>
      <div class='statutory-badge'>✓ Section 16(2)(aa) Multi-Factor Security</div>
      <div class='greeting'>Namaste {recipientName},</div>
      <p>We received a request for <strong>{purposeLabel}</strong> on your GSTRadar AI Chartered Accountant terminal.</p>
      <div class='otp-box'>
        <div class='otp-code'>{otpCode}</div>
        <div class='otp-note'>Valid for 10 minutes • Do not share this statutory OTP with anyone.</div>
      </div>
      <p style='font-size: 13px; color: #64748b;'>If you did not initiate this request, please lock your CA terminal or contact your ICAI firm administrator immediately.</p>
    </div>
    <div class='footer'>
      &copy; 2026 GSTRadar AI • Zero Cloud Egress • Confidential Statutory Audit System<br>
      This is an automated system communication sent under ICAI digital practice guidelines.
    </div>
  </div>
</body>
</html>",
            TextBody = $"Namaste {recipientName},\n\nYour GSTRadar AI statutory OTP for {purposeLabel} is: {otpCode}\n\nThis OTP is valid for 10 minutes.\n\nZero Cloud Egress • DPDP Act 2023 Certified"
        };

        message.Body = builder.ToMessageBody();
        return await SendMimeMessageAsync(message);
    }

    public async Task<bool> SendClientReportEmailAsync(
        string toEmail, 
        string clientName, 
        string period, 
        decimal totalItc, 
        decimal eligibleItc, 
        decimal blockedItc, 
        byte[]? pdfAttachmentBytes, 
        string firmName = "Sharma & Associates", 
        string frn = "014529N")
    {
        var (_, _, _, _, senderEmail, senderName, _, _) = GetSmtpConfig();

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress($"{firmName} (CA)", senderEmail));
        message.To.Add(new MailboxAddress(clientName, toEmail));

        message.Subject = $"Official Section 16(2)(aa) Audit Workpaper & Blocked ITC Notice: {clientName} ({period})";

        var builder = new BodyBuilder
        {
            HtmlBody = $@"
<!DOCTYPE html>
<html>
<head>
  <meta charset='utf-8'>
  <style>
    body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f8fafc; margin: 0; padding: 20px; }}
    .container {{ max-width: 620px; margin: 0 auto; background: #ffffff; border-radius: 12px; border: 1px solid #e2e8f0; overflow: hidden; }}
    .header {{ background: #0f172a; padding: 24px; color: #ffffff; }}
    .firm-title {{ font-size: 18px; font-weight: 800; color: #38bdf8; }}
    .firm-frn {{ font-size: 11px; color: #94a3b8; font-weight: 600; text-transform: uppercase; }}
    .body-content {{ padding: 28px 24px; color: #334155; }}
    .client-title {{ font-size: 16px; font-weight: 700; color: #0f172a; margin-bottom: 4px; }}
    .audit-sub {{ font-size: 13px; color: #64748b; margin-bottom: 20px; }}
    .metrics-table {{ width: 100%; border-collapse: collapse; margin-bottom: 24px; }}
    .metrics-table th {{ background: #f1f5f9; padding: 10px 12px; text-align: left; font-size: 12px; color: #475569; border-bottom: 2px solid #cbd5e1; }}
    .metrics-table td {{ padding: 12px; font-size: 13px; border-bottom: 1px solid #e2e8f0; }}
    .text-emerald {{ color: #059669; font-weight: 700; }}
    .text-rose {{ color: #dc2626; font-weight: 700; }}
    .alert-banner {{ background: #fef2f2; border: 1px solid #fecaca; border-radius: 8px; padding: 14px; margin-bottom: 20px; font-size: 13px; color: #991b1b; line-height: 1.4; }}
    .action-step {{ background: #eff6ff; border-left: 4px solid #2563eb; padding: 12px 16px; border-radius: 4px; margin-bottom: 20px; font-size: 13px; color: #1e40af; }}
    .footer {{ background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 18px 24px; font-size: 11px; color: #64748b; text-align: center; }}
  </style>
</head>
<body>
  <div class='container'>
    <div class='header'>
      <div class='firm-title'>{firmName}</div>
      <div class='firm-frn'>Chartered Accountants • ICAI FRN: {frn}</div>
    </div>
    <div class='body-content'>
      <div class='client-title'>Attn: Accounts & Tax Department — {clientName}</div>
      <div class='audit-sub'>Subject: Section 16(2)(aa) CGST Statutory Reconciliation Report ({period})</div>

      {(blockedItc > 0 ? $@"
      <div class='alert-banner'>
        <strong>⚠️ ACTION REQUIRED BEFORE GSTR-3B FILING:</strong><br>
        Our audit identified <strong>₹{blockedItc:N2}</strong> in Input Tax Credit (ITC) that is currently <strong>BLOCKED</strong> under Section 16(2)(aa) of the CGST Act 2017 because supplier invoices are missing or mismatched in official GSTR-2B.
      </div>" : @"
      <div style='background: #ecfdf5; border: 1px solid #a7f3d0; border-radius: 8px; padding: 14px; margin-bottom: 20px; font-size: 13px; color: #065f46;'>
        <strong>✓ 100% COMPLIANT:</strong> All purchase invoices reconcile with GSTR-2B portal records. Full ITC is eligible.
      </div>")}

      <table class='metrics-table'>
        <thead>
          <tr>
            <th>Metric Classification</th>
            <th style='text-align: right;'>Amount (INR)</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td>Total Purchase Register ITC Audited</td>
            <td style='text-align: right; font-weight: 600;'>₹{totalItc:N2}</td>
          </tr>
          <tr>
            <td>Section 16(2)(aa) Eligible ITC (Matched in 2B)</td>
            <td style='text-align: right;' class='text-emerald'>₹{eligibleItc:N2}</td>
          </tr>
          <tr>
            <td><strong>Blocked ITC (Missing / Rate Mismatch)</strong></td>
            <td style='text-align: right;' class='text-rose'>₹{blockedItc:N2}</td>
          </tr>
        </tbody>
      </table>

      <div class='action-step'>
        <strong>Statutory Next Steps:</strong><br>
        Please review the attached formal Section 16(2)(aa) PDF Workpaper and initiate recovery notices to defaulting vendors immediately. Claiming blocked ITC in GSTR-3B attracts 18% mandatory interest under Section 50(3).
      </div>

      <p style='font-size: 13px; color: #64748b;'>
        The comprehensive audit sheet with itemized invoice numbers, GSTINs, and vendor discrepancies is attached to this email.
      </p>
    </div>
    <div class='footer'>
      Issued by {firmName} • Chartered Accountants • FRN: {frn}<br>
      Generated via GSTRadar AI • Zero Cloud Egress • Certified DPDP Act 2023 Compliant
    </div>
  </div>
</body>
</html>",
            TextBody = $@"STATUTORY RECONCILIATION NOTICE
Firm: {firmName} (FRN: {frn})
Client: {clientName}
Period: {period}

Audit Summary:
- Total Audited ITC: INR {totalItc:N2}
- Eligible ITC (Matched): INR {eligibleItc:N2}
- Blocked ITC (Section 16(2)(aa)): INR {blockedItc:N2}

Please review the attached Section 16(2)(aa) Workpaper PDF and follow up with defaulting vendors."
        };

        if (pdfAttachmentBytes != null && pdfAttachmentBytes.Length > 0)
        {
            var safeClientName = clientName.Replace(" ", "_").Replace(".", "");
            builder.Attachments.Add($"Section-16-2-aa-Audit-Report-{safeClientName}.pdf", pdfAttachmentBytes, new ContentType("application", "pdf"));
        }

        message.Body = builder.ToMessageBody();
        return await SendMimeMessageAsync(message);
    }

    public async Task<bool> SendVendorDeficiencyNoticeEmailAsync(
        string vendorEmail, 
        string vendorName, 
        string invoiceNo, 
        decimal blockedItc, 
        string clientName, 
        string firmName = "Sharma & Associates")
    {
        var (_, _, _, _, senderEmail, senderName, _, _) = GetSmtpConfig();

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress($"{firmName} on behalf of {clientName}", senderEmail));
        message.To.Add(new MailboxAddress(vendorName, vendorEmail));

        message.Subject = $"URGENT STATUTORY NOTICE: Missing GSTR-2B Entry for Invoice #{invoiceNo} (Blocked ITC: ₹{blockedItc:N2})";

        var builder = new BodyBuilder
        {
            HtmlBody = $@"
<!DOCTYPE html>
<html>
<body style='font-family: sans-serif; color: #1e293b; padding: 20px;'>
  <div style='max-width: 580px; margin: auto; border: 1px solid #cbd5e1; border-radius: 8px; padding: 24px;'>
    <h3 style='color: #dc2626;'>Statutory Compliance Notice — Section 16(2)(aa) CGST Act 2017</h3>
    <p>Namaste <strong>{vendorName}</strong>,</p>
    <p>This notice is issued on behalf of <strong>{clientName}</strong> by their statutory tax auditors (<strong>{firmName}</strong>).</p>
    <p>During our monthly GST audit, the following invoice issued by your firm was <strong>NOT found</strong> in our client's official GSTR-2B portal statement:</p>
    <ul>
      <li><strong>Invoice Number:</strong> {invoiceNo}</li>
      <li><strong>Blocked ITC Amount:</strong> ₹{blockedItc:N2}</li>
      <li><strong>Statutory Impact:</strong> Complete Input Tax Credit blocked under Section 16(2)(aa)</li>
    </ul>
    <p style='color: #b91c1c; font-weight: bold;'>
      Action Required: Please immediately file/rectify your GSTR-1 or file IFF for this period to reflect this invoice. Failure to do so may result in payment hold and statutory interest recovery.
    </p>
    <hr style='border: none; border-top: 1px solid #e2e8f0; margin: 20px 0;'>
    <p style='font-size: 11px; color: #64748b;'>{firmName} • Chartered Accountants • GSTRadar AI Automated Audit Dispatch</p>
  </div>
</body>
</html>",
            TextBody = $"Namaste {vendorName},\n\nYeh statutory notice {firmName} ki taraf se hai on behalf of {clientName}.\nAapka Invoice #{invoiceNo} monthly GSTR-2B me missing hai, jiski wajah se ₹{blockedItc:N2} ka ITC block ho gaya hai under Section 16(2)(aa).\n\nKripya apna GSTR-1 turant file karein."
        };

        message.Body = builder.ToMessageBody();
        return await SendMimeMessageAsync(message);
    }
}
