using System.Net;
using System.Net.Http.Headers;

namespace api.Services.Ollama;

public class OllamaHttpClientFactory(IHttpClientFactory httpClientFactory)
{
    public HttpClient Create(OllamaSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.BaseUrl))
        {
            throw new OllamaException(HttpStatusCode.InternalServerError, "Ollama:BaseUrl er ikke sat.");
        }

        var client = httpClientFactory.CreateClient("Ollama");
        client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
        client.Timeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds);

        // Ollama bag en proxy forventer typisk "Authorization: Bearer <nøgle>".
        if (!string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        }

        return client;
    }
}
