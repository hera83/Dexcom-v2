using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using api.Services.Sms.Dtos.Cost;
using api.Services.Sms.Dtos.Errors;
using api.Services.Sms.Dtos.Health;
using api.Services.Sms.Dtos.Sms;
using api.Services.Sms.Dtos.Subscriptions;
using api.Services.Sms.Interfaces;

namespace api.Services.Sms;

public class SmsService(HttpClient httpClient, IConfiguration configuration) : ISmsService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly string? _defaultApiKey = configuration["Sms:ApiKey"];

    public Task<GetHealthResponseDto?> GetHealthAsync(CancellationToken cancellationToken = default) =>
        SendForJsonAsync<GetHealthResponseDto>(HttpMethod.Get, "api/Health/Get", null, null, cancellationToken);

    public Task<GetCurrentCostResponseDto?> GetCurrentCostAsync(string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<GetCurrentCostResponseDto>(HttpMethod.Get, "api/Cost/GetCurrent", null, apiKey, cancellationToken);

    public async Task<IReadOnlyList<GetHistoryCostResponseDto>> GetCostHistoryAsync(string? apiKey = null, CancellationToken cancellationToken = default) =>
        await SendForJsonAsync<List<GetHistoryCostResponseDto>>(HttpMethod.Get, "api/Cost/GetHistory", null, apiKey, cancellationToken) ?? [];

    public Task<GetUsageReportCostResponseDto?> GetUsageReportCostAsync(GetUsageReportCostRequestDto request, string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<GetUsageReportCostResponseDto>(HttpMethod.Post, "api/Cost/GetUsageReport", request, apiKey, cancellationToken);

    public Task<GetBalanceCostResponseDto?> GetBalanceCostAsync(string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<GetBalanceCostResponseDto>(HttpMethod.Get, "api/Cost/GetBalance", null, apiKey, cancellationToken);

    public Task<SendSmsResponseDto?> SendSmsAsync(SendSmsRequestDto request, string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<SendSmsResponseDto>(HttpMethod.Post, "api/Sms/Send", request, apiKey, cancellationToken);

    public Task<GetStatusSmsResponseDto?> GetSmsStatusAsync(GetStatusSmsRequestDto request, string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<GetStatusSmsResponseDto>(HttpMethod.Get, $"api/Sms/Status/{request.MessageId}", null, apiKey, cancellationToken);

    public async Task<IReadOnlyList<ReadSmsResponseDto>> ReadSmsAsync(string? phoneNumber = null, string? apiKey = null, CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(phoneNumber)
            ? "api/Sms/Read"
            : QueryHelpers.AddQueryString("api/Sms/Read", "phoneNumber", phoneNumber);

        return await SendForJsonAsync<List<ReadSmsResponseDto>>(HttpMethod.Get, url, null, apiKey, cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<GetAllSubscriptionsResponseDto>> GetAllSubscriptionsAsync(string? phoneNumber = null, bool? isActive = null, Guid? apiKeyId = null, string? apiKey = null, CancellationToken cancellationToken = default)
    {
        var parameters = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(phoneNumber)) parameters["phoneNumber"] = phoneNumber;
        if (isActive.HasValue) parameters["isActive"] = isActive.Value.ToString().ToLowerInvariant();
        if (apiKeyId.HasValue) parameters["apiKeyId"] = apiKeyId.Value.ToString();
        var url = QueryHelpers.AddQueryString("api/Subscriptions/GetAll", parameters);

        return await SendForJsonAsync<List<GetAllSubscriptionsResponseDto>>(HttpMethod.Get, url, null, apiKey, cancellationToken) ?? [];
    }

    public Task<GetByIdSubscriptionsResponseDto?> GetSubscriptionByIdAsync(Guid id, string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<GetByIdSubscriptionsResponseDto>(HttpMethod.Get, $"api/Subscriptions/GetById/{id}", null, apiKey, cancellationToken);

    public Task<CreateSubscriptionsResponseDto?> CreateSubscriptionAsync(CreateSubscriptionsRequestDto request, string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<CreateSubscriptionsResponseDto>(HttpMethod.Post, "api/Subscriptions/Create", request, apiKey, cancellationToken);

    public Task<UpdateSubscriptionsResponseDto?> UpdateSubscriptionAsync(Guid id, UpdateSubscriptionsRequestDto request, string? apiKey = null, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<UpdateSubscriptionsResponseDto>(HttpMethod.Put, $"api/Subscriptions/Update/{id}", request, apiKey, cancellationToken);

    public Task<bool> DeleteSubscriptionAsync(Guid id, string? apiKey = null, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/Subscriptions/Delete/{id}", apiKey, cancellationToken);

    public Task<bool> DeleteSmsAsync(Guid id, string? apiKey = null, CancellationToken cancellationToken = default) =>
        DeleteAsync($"api/Sms/Delete/{id}", apiKey, cancellationToken);

    private async Task<T?> SendForJsonAsync<T>(HttpMethod method, string relativeUrl, object? payload, string? apiKey, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, relativeUrl, payload, apiKey);
        using var response = await SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonAsync<T>(response, cancellationToken);
    }

    // 404 på en sletning betyder "fandtes ikke" og giver false. Alle andre fejl oversættes.
    private async Task<bool> DeleteAsync(string relativeUrl, string? apiKey, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Delete, relativeUrl, null, apiKey);
        using var response = await SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        return true;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relativeUrl, object? payload, string? apiKey)
    {
        var request = new HttpRequestMessage(method, relativeUrl);

        // En nøgle fra kalderen går forud for Sms:ApiKey.
        var key = string.IsNullOrWhiteSpace(apiKey) ? _defaultApiKey : apiKey;
        if (!string.IsNullOrWhiteSpace(key))
        {
            request.Headers.TryAddWithoutValidation("x-api-key", key);
        }

        if (payload is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");
        }

        return request;
    }

    // Alle kald går herigennem, så manglende BaseUrl, netværksfejl og timeouts oversættes (services.md regel 15).
    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken)
    {
        if (httpClient.BaseAddress is null)
        {
            throw new SmsException(HttpStatusCode.InternalServerError, "Sms:BaseUrl er ikke sat.");
        }

        try
        {
            return await httpClient.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new SmsException(HttpStatusCode.BadGateway, $"Kunne ikke forbinde til SMS-API'et ({httpClient.BaseAddress}): {ex.Message}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SmsException(HttpStatusCode.GatewayTimeout,
                $"SMS-API'et svarede ikke inden for {httpClient.Timeout.TotalSeconds:0} sekunder ({message.RequestUri}).");
        }
    }

    private static async Task<T?> ReadJsonAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(payload))
        {
            return default;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new SmsException(HttpStatusCode.BadGateway,
                $"Uventet svar fra SMS-API'et på {response.RequestMessage?.RequestUri?.AbsolutePath}: kunne ikke læses som {typeof(T).Name}. {ex.Message}");
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = string.IsNullOrWhiteSpace(raw) ? $"SMS-API'et svarede {(int)response.StatusCode}." : raw;
        try
        {
            var error = JsonSerializer.Deserialize<ErrorResponseDto>(raw, JsonOptions);
            message = error?.Detail ?? error?.Title ?? message;
        }
        catch (JsonException)
        {
            // Body'en er ikke ProblemDetails. Brug den rå tekst.
        }

        var endpoint = response.RequestMessage?.RequestUri?.AbsolutePath;

        // 401 og 403 handler om servicens egen nøgle, ikke om klientens x-api-key.
        throw response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => new SmsException(HttpStatusCode.BadGateway,
                $"SMS-API'et afviste servicens nøgle på {endpoint} (Sms:ApiKey eller den medsendte nøgle mangler, er ugyldig eller udløbet). Svar: {message}", response.StatusCode),
            HttpStatusCode.Forbidden => new SmsException(HttpStatusCode.Forbidden,
                $"Nøglen til SMS-API'et har ikke adgang til {endpoint}. Svar: {message}", response.StatusCode),
            _ => new SmsException(response.StatusCode, message, response.StatusCode)
        };
    }
}
