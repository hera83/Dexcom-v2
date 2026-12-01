using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using api.Infrastructure.Routing;
using api.Repositories.ApiKeys.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace api.Infrastructure.Authentication;

public class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    IConfiguration configuration,
    IApiKeyRepository apiKeyRepository,
    IProblemDetailsService problemDetailsService) : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, loggerFactory, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var providedKey = ReadKey();
        if (string.IsNullOrWhiteSpace(providedKey))
        {
            return AuthenticateResult.NoResult();
        }

        var providedHash = ApiKeyGenerator.Hash(providedKey);

        // 1. Master-nøglen. Begge sider hashes, så FixedTimeEquals altid sammenligner lige lange værdier.
        var masterKey = configuration["ApiKeys:MasterKey"];
        if (!string.IsNullOrWhiteSpace(masterKey) &&
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(providedHash), Encoding.ASCII.GetBytes(ApiKeyGenerator.Hash(masterKey))))
        {
            return Success(new Claim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Master));
        }

        // 2. Standard-nøgler i tabellen ApiKeys.
        var apiKey = await apiKeyRepository.GetValidByHashAsync(providedHash, Context.RequestAborted);
        if (apiKey is null)
        {
            return AuthenticateResult.Fail("Ugyldig API-nøgle.");
        }

        return Success(
            new Claim(ApiKeyClaimTypes.KeyType, ApiKeyClaimTypes.Standard),
            new Claim(ApiKeyClaimTypes.KeyId, apiKey.Id.ToString()));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (!McpPath.IsMcpRequest(Context))
        {
            return WriteProblemAsync(StatusCodes.Status401Unauthorized, "API-nøgle mangler eller er ugyldig",
                $"Send en gyldig nøgle i headeren {ApiKeyAuthenticationOptions.HeaderName}.");
        }

        // MCP-standarden: 401 fortæller, at der forventes et Bearer-token (RFC 9110 og RFC 6750).
        Response.Headers.WWWAuthenticate = ApiKeyAuthenticationOptions.BearerScheme;
        return WriteProblemAsync(StatusCodes.Status401Unauthorized, "API-nøgle mangler eller er ugyldig",
            $"Send en gyldig nøgle i headeren Authorization som Bearer-token ({ApiKeyAuthenticationOptions.BearerScheme} <nøgle>). " +
            $"Headeren {ApiKeyAuthenticationOptions.HeaderName} bruges ikke på /mcp.");
    }

    // Forklar, at master-nøglen ikke virker på /mcp (mcp.md).
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties) =>
        WriteProblemAsync(StatusCodes.Status403Forbidden, "Ingen adgang",
            McpPath.IsMcpRequest(Context)
                ? "MCP kræver en udstedt API-nøgle (Keys/Create). Master-nøglen virker kun på API'et."
                : "API-nøglen har ikke rettighed til dette endpoint.");

    // /mcp følger MCP-standarden og læser nøglen fra Authorization: Bearer <nøgle>. Resten af API'et bruger x-api-key.
    // Det er den samme nøgle og det samme opslag begge steder.
    private string ReadKey()
    {
        if (!McpPath.IsMcpRequest(Context))
        {
            return Request.Headers[ApiKeyAuthenticationOptions.HeaderName].ToString();
        }

        return AuthenticationHeaderValue.TryParse(Request.Headers.Authorization.ToString(), out var authorization) &&
               string.Equals(authorization.Scheme, ApiKeyAuthenticationOptions.BearerScheme, StringComparison.OrdinalIgnoreCase)
            ? authorization.Parameter ?? string.Empty
            : string.Empty;
    }

    private AuthenticateResult Success(params Claim[] claims)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private async Task WriteProblemAsync(int statusCode, string title, string detail)
    {
        Response.StatusCode = statusCode;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = Context,
            ProblemDetails = new ProblemDetails { Status = statusCode, Title = title, Detail = detail }
        });
    }
}
