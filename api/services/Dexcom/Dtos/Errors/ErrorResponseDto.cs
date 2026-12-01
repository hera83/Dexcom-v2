namespace api.Services.Dexcom.Dtos.Errors;

/// <summary>
/// Dexcoms fejl-body, som kommer med HTTP 500: <c>{ "Code", "Message", "SubCode", "TypeName" }</c>.
/// Servicen bruger kun Code og Message. Kan body'en ikke læses (fx HTML fra Cloudflare), er der ingen kode.
/// </summary>
public sealed class ErrorResponseDto
{
    public string? Code { get; set; }
    public string? Message { get; set; }
}
