using System.Text.Json.Serialization;

namespace api.Services.Dexcom.Dtos.General;

/// <summary>Dexcom-serverens ur: <c>{ "DateTime": "/Date(…)/", "OffsetMinutes": 0 }</c>.</summary>
public sealed class GetSystemUtcTimeResponseDto
{
    /// <summary>Serverens tid i UTC (Dexcoms "DateTime").</summary>
    [JsonPropertyName("DateTime")]
    [JsonRequired]
    public DateTimeOffset UtcTime { get; set; }

    /// <summary>Serverens tidszone i minutter (Dexcoms "OffsetMinutes", normalt 0).</summary>
    public int OffsetMinutes { get; set; }
}
