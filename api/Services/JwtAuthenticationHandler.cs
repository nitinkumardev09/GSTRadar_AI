using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace GSTRadar.Api.Services;

public class JwtAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IJwtTokenService _jwt;

    public JwtAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IJwtTokenService jwt)
        : base(options, logger, encoder)
    {
        _jwt = jwt;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? token = null;

        if (Request.Headers.TryGetValue("Authorization", out var authHeaderValues))
        {
            var authHeader = authHeaderValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                token = authHeader["Bearer ".Length..].Trim();
            }
        }

        // Support direct PDF / Audit sheet export windows via query token
        if (string.IsNullOrWhiteSpace(token) && Request.Query.TryGetValue("token", out var queryTokenValues))
        {
            token = queryTokenValues.FirstOrDefault();
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!_jwt.ValidateToken(token, out var claims) || claims == null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid or expired JWT token."));
        }

        var identityClaims = new List<Claim>();

        if (claims.TryGetValue("sub", out var sub) && sub != null)
            identityClaims.Add(new Claim(ClaimTypes.NameIdentifier, sub.ToString()!));

        if (claims.TryGetValue("email", out var email) && email != null)
            identityClaims.Add(new Claim(ClaimTypes.Email, email.ToString()!));

        if (claims.TryGetValue("name", out var name) && name != null)
            identityClaims.Add(new Claim(ClaimTypes.Name, name.ToString()!));

        if (claims.TryGetValue("role", out var role) && role != null)
            identityClaims.Add(new Claim(ClaimTypes.Role, role.ToString()!));

        if (claims.TryGetValue("firm_id", out var firmId) && firmId != null)
            identityClaims.Add(new Claim("firm_id", firmId.ToString()!));

        if (claims.TryGetValue("frn", out var frn) && frn != null)
            identityClaims.Add(new Claim("frn", frn.ToString()!));

        if (claims.TryGetValue("firm_name", out var firmName) && firmName != null)
            identityClaims.Add(new Claim("firm_name", firmName.ToString()!));

        var identity = new ClaimsIdentity(identityClaims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
