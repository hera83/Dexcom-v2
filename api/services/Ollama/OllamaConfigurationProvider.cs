using api.Services.Ollama.Interfaces;

namespace api.Services.Ollama;

public class OllamaConfigurationProvider(IConfiguration configuration) : IOllamaConfigurationProvider
{
    public Task<OllamaSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var settings = new OllamaSettings
        {
            BaseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434/api",
            ApiKey = configuration["Ollama:ApiKey"],
            UseStreamingByDefault = bool.TryParse(configuration["Ollama:UseStreamingByDefault"], out var streaming) && streaming,
            RequestTimeoutSeconds = int.TryParse(configuration["Ollama:RequestTimeoutSeconds"], out var timeout) && timeout > 0 ? timeout : 300,
            DefaultChatModel = configuration["Ollama:DefaultChatModel"],
            DefaultGenerateModel = configuration["Ollama:DefaultGenerateModel"],
            DefaultEmbeddingModel = configuration["Ollama:DefaultEmbeddingModel"],
            DefaultKeepAlive = configuration["Ollama:DefaultKeepAlive"],
            DefaultLanguage = configuration["Ollama:DefaultLanguage"],
        };

        return Task.FromResult(settings);
    }
}
