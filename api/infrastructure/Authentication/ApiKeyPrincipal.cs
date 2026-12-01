using System.Security.Claims;

namespace api.Infrastructure.Authentication;

public static class ApiKeyPrincipal
{
    /// <summary>
    /// Id'et på standard-nøglen, der kalder (claimet key_id). Det er også familiens id. null for master-nøglen.
    /// </summary>
    public static Guid? GetKeyId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ApiKeyClaimTypes.KeyId), out var id) ? id : null;
}
