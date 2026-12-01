using api.Services.AiGateway;
using api.Services.Dexcom;
using api.Services.Mail;
using api.Services.Ollama;
using api.Services.Sms;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace api.Infrastructure.ErrorHandling;

public class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, detail) = exception switch
        {
            // Én linje pr. service med egen exception (services.md regel 14).
            AiGatewayException ex => ((int)ex.StatusCode, ex.Message),
            OllamaException ex => ((int)ex.StatusCode, ex.Message),
            SmsException ex => ((int)ex.StatusCode, ex.Message),
            MailException ex => ((int)ex.StatusCode, ex.Message),
            DexcomException ex => ((int)ex.StatusCode, ex.Message),
            _ => (StatusCodes.Status500InternalServerError, environment.IsDevelopment() ? exception.Message : null)
        };

        // Den oprindelige sti ligger i featuren, hvis UseExceptionHandler har skrevet Request.Path om.
        var path = httpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path ?? httpContext.Request.Path.Value;

        // 4xx fra en ekstern service (fx en AiGateway-nøgle uden admin-rettighed) er forventelige
        // og logges som Warning. Alt fra 500 og op er fejl.
        logger.Log(statusCode >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception, "Unhandled exception while processing {Method} {Path}", httpContext.Request.Method, path);

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Detail = detail
            }
        });
    }
}
