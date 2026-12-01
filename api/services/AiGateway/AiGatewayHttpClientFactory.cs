using System.Net;

namespace api.Services.AiGateway;

public class AiGatewayHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public HttpClient Create(AiGatewaySettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
        {
            throw new AiGatewayException(HttpStatusCode.InternalServerError, "AiGateway:BaseUrl er ikke sat.");
        }

        var client = httpClientFactory.CreateClient("AiGateway");
        client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);

        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            client.DefaultRequestHeaders.Add("X-Api-Key", settings.ApiKey);
        }

        return client;
    }
}
