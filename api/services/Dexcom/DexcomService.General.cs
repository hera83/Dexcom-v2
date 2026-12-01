using api.Services.Dexcom.Dtos.General;

namespace api.Services.Dexcom;

// Gruppen General: serverens tid og login i to trin. LoginPublisherAccountByName er bevidst udeladt, fordi den er upålidelig.
public partial class DexcomService
{
    public async Task<GetSystemUtcTimeResponseDto> GetSystemUtcTimeAsync(CancellationToken cancellationToken = default)
    {
        const string path = "General/SystemUtcTime";
        var (statusCode, payload) = await GetAsync(path, cancellationToken);
        return Deserialize<GetSystemUtcTimeResponseDto>(payload, path, statusCode);
    }

    public async Task<Guid> AuthenticatePublisherAccountAsync(AuthenticatePublisherAccountRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var accountName = RequireText(request.AccountName, nameof(request.AccountName)).Trim();
        var password = RequireText(request.Password, nameof(request.Password));
        var applicationId = await GetApplicationIdAsync(cancellationToken);

        const string path = "General/AuthenticatePublisherAccount";
        var (statusCode, payload) = await PostAsync(path, path,
            new { accountName, password, applicationId },
            isLogin: true, [accountName, password], cancellationToken);

        // Nul-GUID'en betyder et fejlet login, også når status er 200.
        var accountId = ReadIdentifier(payload, path, statusCode);
        return accountId != Guid.Empty ? accountId : throw InvalidCredentials(statusCode);
    }

    public async Task<Guid> LoginPublisherAccountByIdAsync(LoginPublisherAccountByIdRequestDto request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireId(request.AccountId, nameof(request.AccountId));
        var password = RequireText(request.Password, nameof(request.Password));
        var applicationId = await GetApplicationIdAsync(cancellationToken);

        const string path = "General/LoginPublisherAccountById";
        var (statusCode, payload) = await PostAsync(path, path,
            new { accountId = request.AccountId, password, applicationId },
            isLogin: true, [password], cancellationToken);

        var sessionId = ReadIdentifier(payload, path, statusCode);
        return sessionId != Guid.Empty ? sessionId : throw InvalidCredentials(statusCode);
    }
}
