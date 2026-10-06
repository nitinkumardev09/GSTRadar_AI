using System.Security.Claims;

namespace GSTRadar.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetFirmId(this ClaimsPrincipal principal)
    {
        var firmIdClaim = principal.FindFirst("firm_id")?.Value;
        return Guid.TryParse(firmIdClaim, out var guid) ? guid : null;
    }

    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var subClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? principal.FindFirst("sub")?.Value;
        return Guid.TryParse(subClaim, out var guid) ? guid : null;
    }

    public static string? GetUserRole(this ClaimsPrincipal principal)
    {
        return principal.FindFirst(ClaimTypes.Role)?.Value;
    }
}
