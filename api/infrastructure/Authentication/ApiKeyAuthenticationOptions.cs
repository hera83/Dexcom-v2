using Microsoft.AspNetCore.Authentication;

namespace api.Infrastructure.Authentication;

public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    public const string Scheme = "ApiKey";
    public const string HeaderName = "x-api-key";

    /// <summary>Skemaet i Authorization-headeren på /mcp (MCP-standarden): Authorization: Bearer &lt;nøgle&gt;.</summary>
    public const string BearerScheme = "Bearer";
}
