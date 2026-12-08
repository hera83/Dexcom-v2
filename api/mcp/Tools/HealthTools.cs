using System.ComponentModel;
using api.Dtos.Health;
using ModelContextProtocol.Server;

namespace api.Mcp.Tools;

// Tvillingen til HealthController.
[McpServerToolType]
public class HealthTools
{
    // Ingen [AllowAnonymous]: /mcp kræver altid en nøgle (mcp.md regel 25).
    [McpServerTool(Name = "health_get", Title = "Tjek serverens status",
        ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("""
        Returnerer serverens status og den aktuelle tid i UTC.
        Brug den til at tjekke, at serveren svarer, eller til at kende serverens tid. Den siger ikke noget om forbindelsen til Dexcom.
        Adgang: Alle nøgler (master-nøglen og udstedte nøgler).
        Fejl: ingen forventede.
        API: GET /api/Health/Get
        """)]
    public static GetHealthResponseDto Get() =>
        HealthMapper.ToGetHealthResponseDto("Healthy", DateTime.UtcNow);
}
