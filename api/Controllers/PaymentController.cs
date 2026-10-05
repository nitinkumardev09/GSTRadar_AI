using Microsoft.AspNetCore.Mvc;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

public class CreatePaymentOrderRequest
{
    public string PlanTier { get; set; } = "FIRM_PRO";
    public decimal Amount { get; set; } = 2999.00m;
    public Guid? FirmId { get; set; }
}

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly IRazorpayPaymentService _paymentService;
    private readonly IConfiguration _config;

    public PaymentController(IRazorpayPaymentService paymentService, IConfiguration config)
    {
        _paymentService = paymentService;
        _config = config;
    }

    [HttpGet("config")]
    public IActionResult GetPaymentConfig()
    {
        return Ok(new
        {
            keyId = _config["Razorpay:KeyId"] ?? "rzp_test_GSTRadarCA2026",
            companyName = _config["Razorpay:CompanyName"] ?? "GSTRadar AI (ICAI SaaS)",
            currency = _config["Razorpay:Currency"] ?? "INR"
        });
    }

    [HttpPost("create-order")]
    public async Task<IActionResult> CreateOrder([FromBody] CreatePaymentOrderRequest req)
    {
        decimal amount = req.Amount > 0 ? req.Amount : (req.PlanTier.ToUpperInvariant() switch
        {
            "STARTER" => 1299.00m,
            "FIRM_PRO" => 2999.00m,
            "ENTERPRISE" => 5999.00m,
            "SURGE_PACK" => 499.00m,
            _ => 2999.00m
        });

        var order = await _paymentService.CreateOrderAsync(req.PlanTier, amount, req.FirmId);
        return Ok(order);
    }

    [HttpPost("verify-payment")]
    public async Task<IActionResult> VerifyPayment([FromBody] RazorpayVerificationRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.RazorpayPaymentId) || string.IsNullOrWhiteSpace(req.RazorpayOrderId))
        {
            return BadRequest(new { success = false, message = "Missing Razorpay order or payment ID." });
        }

        bool isValid = _paymentService.VerifySignature(req.RazorpayOrderId, req.RazorpayPaymentId, req.RazorpaySignature);
        if (!isValid)
        {
            return BadRequest(new { success = false, message = "Invalid Razorpay payment signature. Verification failed." });
        }

        var updatedSub = await _paymentService.ProcessPaymentSuccessAsync(req);

        return Ok(new
        {
            success = true,
            message = "Razorpay payment verified successfully! CA Station plan upgraded.",
            paymentId = req.RazorpayPaymentId,
            orderId = req.RazorpayOrderId,
            planTier = updatedSub?.PlanTier.ToString(),
            scansQuota = updatedSub?.ScansQuota,
            scansUsed = updatedSub?.ScansUsed,
            price = updatedSub?.Price
        });
    }
}
