using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Services.Ollama.Dtos.Chat;
using api.Services.Ollama.Dtos.Embed;
using api.Services.Ollama.Dtos.Errors;
using api.Services.Ollama.Dtos.Generate;
using api.Services.Ollama.Dtos.Models;
using api.Services.Ollama.Dtos.Version;
using api.Services.Ollama.Interfaces;

namespace api.Services.Ollama;

public class OllamaService(
    IOllamaConfigurationProvider configurationProvider,
    OllamaHttpClientFactory httpClientFactory) : IOllamaService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<GenerateResponseDto> GenerateAsync(GenerateRequestDto request, CancellationToken cancellationToken = default)
    {
        request.Stream ??= false;
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<GenerateRequestDto, GenerateResponseDto>(client, "generate", request, cancellationToken);
    }

    public async Task<ChatResponseDto> ChatAsync(ChatRequestDto request, CancellationToken cancellationToken = default)
    {
        request.Stream ??= false;
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<ChatRequestDto, ChatResponseDto>(client, "chat", request, cancellationToken);
    }

    public async IAsyncEnumerable<ChatResponseDto> ChatStreamAsync(ChatRequestDto request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        request.Stream = true;
        using var client = await CreateClientAsync(cancellationToken);
        using var response = await SendJsonAsync(client, HttpMethod.Post, "chat", request, cancellationToken, HttpCompletionOption.ResponseHeadersRead);
        await EnsureSuccessAsync(response, cancellationToken);

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (true)
        {
            string? line;
            try
            {
                line = await reader.ReadLineAsync(cancellationToken);
            }
            catch (IOException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new OllamaException(HttpStatusCode.BadGateway, $"Forbindelsen til Ollama blev afbrudt under streaming fra chat: {ex.Message}");
            }

            if (line is null)
            {
                break;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            yield return Deserialize<ChatResponseDto>(line, "chat");
        }
    }

    public async Task<EmbedResponseDto> EmbedAsync(EmbedRequestDto request, CancellationToken cancellationToken = default)
    {
        request.Truncate ??= true;
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<EmbedRequestDto, EmbedResponseDto>(client, "embed", request, cancellationToken);
    }

    public async Task<ListModelsResponseDto> ListModelsAsync(CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await GetAsync<ListModelsResponseDto>(client, "tags", cancellationToken);
    }

    public async Task<ListRunningModelsResponseDto> ListRunningModelsAsync(CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await GetAsync<ListRunningModelsResponseDto>(client, "ps", cancellationToken);
    }

    public async Task<ShowModelResponseDto> ShowModelAsync(ShowModelRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<ShowModelRequestDto, ShowModelResponseDto>(client, "show", request, cancellationToken);
    }

    public async Task<ModelStatusResponseDto> CreateModelAsync(CreateModelRequestDto request, CancellationToken cancellationToken = default)
    {
        request.Stream ??= false;
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<CreateModelRequestDto, ModelStatusResponseDto>(client, "create", request, cancellationToken);
    }

    public async Task<bool> CopyModelAsync(CopyModelRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var response = await SendJsonAsync(client, HttpMethod.Post, "copy", request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return true;
    }

    public async Task<ModelStatusResponseDto> PullModelAsync(PullModelRequestDto request, CancellationToken cancellationToken = default)
    {
        request.Stream ??= false;
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<PullModelRequestDto, ModelStatusResponseDto>(client, "pull", request, cancellationToken);
    }

    public async Task<ModelStatusResponseDto> PushModelAsync(PushModelRequestDto request, CancellationToken cancellationToken = default)
    {
        request.Stream ??= false;
        using var client = await CreateClientAsync(cancellationToken);
        return await PostAsync<PushModelRequestDto, ModelStatusResponseDto>(client, "push", request, cancellationToken);
    }

    public async Task<bool> DeleteModelAsync(DeleteModelRequestDto request, CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        using var response = await SendJsonAsync(client, HttpMethod.Delete, "delete", request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return true;
    }

    public async Task<VersionResponseDto> GetVersionAsync(CancellationToken cancellationToken = default)
    {
        using var client = await CreateClientAsync(cancellationToken);
        return await GetAsync<VersionResponseDto>(client, "version", cancellationToken);
    }

    private async Task<HttpClient> CreateClientAsync(CancellationToken cancellationToken)
    {
        var settings = await configurationProvider.GetActiveConfigurationAsync(cancellationToken);
        return httpClientFactory.Create(settings);
    }

    private static async Task<TResponse> GetAsync<TResponse>(HttpClient client, string endpoint, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(client, new HttpRequestMessage(HttpMethod.Get, endpoint), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<TResponse>(response, cancellationToken);
    }

    private static async Task<TResponse> PostAsync<TRequest, TResponse>(HttpClient client, string endpoint, TRequest request, CancellationToken cancellationToken)
    {
        using var response = await SendJsonAsync(client, HttpMethod.Post, endpoint, request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<TResponse>(response, cancellationToken);
    }

    private static Task<HttpResponseMessage> SendJsonAsync<TRequest>(
        HttpClient client,
        HttpMethod method,
        string endpoint,
        TRequest request,
        CancellationToken cancellationToken,
        HttpCompletionOption completionOption = HttpCompletionOption.ResponseContentRead)
    {
        var message = new HttpRequestMessage(method, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(request, JsonOptions), Encoding.UTF8, "application/json")
        };

        return SendAsync(client, message, cancellationToken, completionOption);
    }

    // Alle kald går herigennem, så netværksfejl og timeouts bliver til 502/504 (services.md regel 15).
    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpRequestMessage message,
        CancellationToken cancellationToken,
        HttpCompletionOption completionOption = HttpCompletionOption.ResponseContentRead)
    {
        try
        {
            return await client.SendAsync(message, completionOption, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new OllamaException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til Ollama ({client.BaseAddress}): {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OllamaException(HttpStatusCode.GatewayTimeout,
                $"Ollama svarede ikke inden for {client.Timeout.TotalSeconds:0} sekunder ({message.RequestUri}). Timeout styres af Ollama:RequestTimeoutSeconds.");
        }
    }

    private static async Task<TResponse> ReadJsonAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        return Deserialize<TResponse>(payload, response.RequestMessage?.RequestUri?.AbsolutePath);
    }

    // Passer svaret ikke til DTO'en, kastes en OllamaException med 502, der nævner endpointet og typen.
    private static TResponse Deserialize<TResponse>(string payload, string? endpoint)
    {
        try
        {
            return JsonSerializer.Deserialize<TResponse>(payload, JsonOptions) ?? throw new JsonException("Svaret var tomt.");
        }
        catch (JsonException ex)
        {
            throw new OllamaException(HttpStatusCode.BadGateway,
                $"Uventet svar fra Ollama på {endpoint}: kunne ikke læses som {typeof(TResponse).Name}. {ex.Message}");
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = string.IsNullOrWhiteSpace(raw) ? $"Ollama svarede {(int)response.StatusCode}." : raw;
        try
        {
            var error = JsonSerializer.Deserialize<ErrorResponseDto>(raw, JsonOptions);
            if (!string.IsNullOrWhiteSpace(error?.Error))
            {
                message = error.Error;
            }
        }
        catch (JsonException)
        {
            // Body'en er ikke Ollamas fejlformat. Brug den rå tekst.
        }

        var endpoint = response.RequestMessage?.RequestUri?.AbsolutePath;

        // 401 og 403 handler om servicens egen nøgle (Ollama:ApiKey), ikke om klientens x-api-key.
        throw response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new OllamaException(HttpStatusCode.BadGateway,
                $"Ollama afviste servicens nøgle på {endpoint} (Ollama:ApiKey mangler, er ugyldig eller udløbet). Svar: {message}", response.StatusCode),
            HttpStatusCode.Forbidden => new OllamaException(HttpStatusCode.Forbidden,
                $"Nøglen i Ollama:ApiKey har ikke adgang til {endpoint} i Ollama. Svar: {message}", response.StatusCode),
            _ => new OllamaException(response.StatusCode, message, response.StatusCode)
        };
    }
}
