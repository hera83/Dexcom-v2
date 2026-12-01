namespace api.Infrastructure.Routing;

public static class McpPath
{
    public const string Prefix = "/mcp";

    public static bool IsMcpRequest(HttpContext context) => context.Request.Path.StartsWithSegments(Prefix);
}
