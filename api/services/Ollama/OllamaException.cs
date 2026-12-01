using System.Net;

namespace api.Services.Ollama;

public class OllamaException(
    HttpStatusCode statusCode,
    string message,
    HttpStatusCode? upstreamStatusCode = null) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Statuskoden fra Ollama, eller null hvis Ollama ikke kunne nås eller svaret ikke kunne læses.</summary>
    public HttpStatusCode? UpstreamStatusCode { get; } = upstreamStatusCode;
}
