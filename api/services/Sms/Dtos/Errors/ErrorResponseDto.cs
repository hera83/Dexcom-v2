namespace api.Services.Sms.Dtos.Errors;

/// <summary>SMS-API'ets fejl-body (ProblemDetails). Kan den ikke læses, bruger servicen den rå tekst.</summary>
public class ErrorResponseDto
{
    public int? Status { get; set; }
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public string? TraceId { get; set; }
}
