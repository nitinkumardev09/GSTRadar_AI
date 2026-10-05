using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Xunit;
using GSTRadar.Api.Services;

namespace GSTRadar.Tests;

public class RazorpayPaymentTests
{
    private readonly IConfiguration _config;
    private readonly string _secret = "test_secret_key_gst_2026";

    public RazorpayPaymentTests()
    {
        var settings = new Dictionary<string, string?>
        {
            { "Razorpay:KeyId", "rzp_test_123456" },
            { "Razorpay:KeySecret", _secret },
            { "Razorpay:CompanyName", "GSTRadar AI" }
        };

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();
    }

    [Fact]
    public void VerifySignature_WithValidHmac_ShouldReturnTrue()
    {
        // Arrange
        var service = new RazorpayPaymentService(_config, null!);
        string orderId = "order_123456789";
        string paymentId = "pay_987654321";

        string payload = $"{orderId}|{paymentId}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));
        byte[] hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        string validSignature = Convert.ToHexString(hashBytes).ToLowerInvariant();

        // Act
        bool isValid = service.VerifySignature(orderId, paymentId, validSignature);

        // Assert
        Assert.True(isValid);
    }

    [Fact]
    public void VerifySignature_WithTamperedSignature_ShouldReturnFalse()
    {
        // Arrange
        var service = new RazorpayPaymentService(_config, null!);
        string orderId = "order_123456789";
        string paymentId = "pay_987654321";
        string tamperedSignature = "bad_signature_attempt_00000000";

        // Act
        bool isValid = service.VerifySignature(orderId, paymentId, tamperedSignature);

        // Assert
        Assert.False(isValid);
    }

    [Fact]
    public async Task CreateOrderAsync_ShouldCalculatePaiseCorrectly()
    {
        // Arrange
        var service = new RazorpayPaymentService(_config, null!);
        decimal rupees = 2999.00m;

        // Act
        var order = await service.CreateOrderAsync("FIRM_PRO", rupees, null);

        // Assert
        Assert.Equal(299900L, order.AmountPaise); // ₹2,999 = 299,900 paise
        Assert.Equal("INR", order.Currency);
        Assert.StartsWith("order_gst_", order.OrderId);
    }
}
