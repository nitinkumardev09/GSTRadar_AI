using Xunit;
using Microsoft.Extensions.Configuration;
using GSTRadar.Api.Services;
using GSTRadar.Api.Domain.Entities;
using GSTRadar.Api.Domain.Enums;

namespace GSTRadar.Tests;

public class JwtAuthTests
{
    private readonly IJwtTokenService _jwt;

    public JwtAuthTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Jwt:SecretKey", "TestSecretKey_For_Zero_Cloud_Egress_Section_16_2_aa_CA_Recon_Platform_2026!" }
            })
            .Build();

        _jwt = new JwtTokenService(config);
    }

    [Fact]
    public void GenerateToken_AndValidateToken_ShouldSucceedWithValidClaims()
    {
        var firmId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var user = new User
        {
            Id = userId,
            FirmId = firmId,
            FullName = "CA Nitin Sharma",
            Email = "sharma.ca@firm.in",
            Role = UserRole.PARTNER,
            Avatar = "NS"
        };

        var firm = new Firm
        {
            Id = firmId,
            FirmName = "Sharma & Associates",
            Frn = "014529N",
            City = "New Delhi"
        };

        var token = _jwt.GenerateToken(user, firm);
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var isValid = _jwt.ValidateToken(token, out var claims);
        Assert.True(isValid);
        Assert.NotNull(claims);
        Assert.Equal(userId.ToString(), claims["sub"]?.ToString());
        Assert.Equal("sharma.ca@firm.in", claims["email"]?.ToString());
        Assert.Equal("PARTNER", claims["role"]?.ToString());
        Assert.Equal(firmId.ToString(), claims["firm_id"]?.ToString());
        Assert.Equal("014529N", claims["frn"]?.ToString());
    }

    [Fact]
    public void TamperedToken_ShouldFailValidation()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirmId = Guid.NewGuid(),
            FullName = "CA Article Assistant",
            Email = "article@firm.in",
            Role = UserRole.ARTICLE_ASSISTANT
        };

        var token = _jwt.GenerateToken(user, null);
        var tamperedToken = token.Substring(0, token.Length - 5) + "XXXXX";

        var isValid = _jwt.ValidateToken(tamperedToken, out var claims);
        Assert.False(isValid);
        Assert.Null(claims);
    }
}
