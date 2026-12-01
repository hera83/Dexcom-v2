using System.Net;

namespace api.Services.Mail;

public class MailException(HttpStatusCode statusCode, string message) : Exception(message)
{
    /// <summary>Statuskoden, appen svarer med (se GlobalExceptionHandler).</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;
}
