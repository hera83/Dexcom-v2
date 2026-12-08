using api.Extensions;
using api.Repositories.ApiKeys.Dtos;

namespace api.Dtos.Keys;

public static class KeysMapper
{
    public static CreateApiKeyDto ToCreateApiKeyDto(this CreateKeysRequestDto request) => new()
    {
        Name = request.Name,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAtUtc = request.ExpiresAtUtc?.ToUtc()
    };

    public static UpdateApiKeyDto ToUpdateApiKeyDto(this UpdateKeysRequestDto request) => new()
    {
        Name = request.Name,
        IsActive = request.IsActive,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAtUtc = request.ExpiresAtUtc?.ToUtc()
    };

    public static GetAllKeysResponseDto ToGetAllKeysResponseDto(this ApiKeyDto key) => new()
    {
        Id = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAtUtc = key.ExpiresAtUtc,
        CreatedAtUtc = key.CreatedAtUtc,
        UpdatedAtUtc = key.UpdatedAtUtc,
        RolledOverAtUtc = key.RolledOverAtUtc
    };

    public static GetByIdKeysResponseDto ToGetByIdKeysResponseDto(this ApiKeyDto key) => new()
    {
        Id = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAtUtc = key.ExpiresAtUtc,
        CreatedAtUtc = key.CreatedAtUtc,
        UpdatedAtUtc = key.UpdatedAtUtc,
        RolledOverAtUtc = key.RolledOverAtUtc
    };

    public static CreateKeysResponseDto ToCreateKeysResponseDto(this IssuedApiKeyDto issued) => new()
    {
        Id = issued.ApiKey.Id,
        Name = issued.ApiKey.Name,
        Key = issued.RawKey,
        KeyPreview = issued.ApiKey.KeyPreview,
        IsActive = issued.ApiKey.IsActive,
        ContactName = issued.ApiKey.ContactName,
        ContactNote = issued.ApiKey.ContactNote,
        ExpiresAtUtc = issued.ApiKey.ExpiresAtUtc,
        CreatedAtUtc = issued.ApiKey.CreatedAtUtc,
        UpdatedAtUtc = issued.ApiKey.UpdatedAtUtc,
        RolledOverAtUtc = issued.ApiKey.RolledOverAtUtc
    };

    public static UpdateKeysResponseDto ToUpdateKeysResponseDto(this ApiKeyDto key) => new()
    {
        Id = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAtUtc = key.ExpiresAtUtc,
        CreatedAtUtc = key.CreatedAtUtc,
        UpdatedAtUtc = key.UpdatedAtUtc,
        RolledOverAtUtc = key.RolledOverAtUtc
    };

    public static RolloverKeysResponseDto ToRolloverKeysResponseDto(this IssuedApiKeyDto issued) => new()
    {
        Id = issued.ApiKey.Id,
        Name = issued.ApiKey.Name,
        Key = issued.RawKey,
        KeyPreview = issued.ApiKey.KeyPreview,
        IsActive = issued.ApiKey.IsActive,
        ContactName = issued.ApiKey.ContactName,
        ContactNote = issued.ApiKey.ContactNote,
        ExpiresAtUtc = issued.ApiKey.ExpiresAtUtc,
        CreatedAtUtc = issued.ApiKey.CreatedAtUtc,
        UpdatedAtUtc = issued.ApiKey.UpdatedAtUtc,
        RolledOverAtUtc = issued.ApiKey.RolledOverAtUtc
    };
}
