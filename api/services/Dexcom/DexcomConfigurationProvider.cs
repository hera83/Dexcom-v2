using api.Services.Dexcom.Interfaces;

namespace api.Services.Dexcom;

// Ingen standardværdier i koden: mangler en værdi, giver kaldet 500 med nøglens navn (DexcomHttpClientFactory og DexcomService).
public class DexcomConfigurationProvider(IConfiguration configuration) : IDexcomConfigurationProvider
{
    public Task<DexcomSettings> GetActiveConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var settings = new DexcomSettings
        {
            BaseUrl = configuration["Dexcom:BaseUrl"] ?? string.Empty,
            ApplicationId = configuration["Dexcom:ApplicationId"] ?? string.Empty
        };

        return Task.FromResult(settings);
    }
}
