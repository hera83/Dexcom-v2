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
        ExpiresAt = request.ExpiresAtUtc?.ToUtc()
    };

    public static UpdateApiKeyDto ToUpdateApiKeyDto(this UpdateKeysRequestDto request) => new()
    {
        Name = request.Name,
        IsActive = request.IsActive,
        ContactName = request.ContactName,
        ContactNote = request.ContactNote,
        ExpiresAt = request.ExpiresAtUtc?.ToUtc()
    };

    public static GetAllKeysResponseDto ToGetAllKeysResponseDto(this ApiKeyDto key) => new()
    {
        Id = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAtUtc = key.ExpiresAt,
        CreatedAtUtc = key.CreatedAt,
        UpdatedAtUtc = key.UpdatedAt,
        RolledOverAtUtc = key.RolledOverAt
    };

    public static GetByIdKeysResponseDto ToGetByIdKeysResponseDto(this ApiKeyDto key) => new()
    {
        Id = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAtUtc = key.ExpiresAt,
        CreatedAtUtc = key.CreatedAt,
        UpdatedAtUtc = key.UpdatedAt,
        RolledOverAtUtc = key.RolledOverAt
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
        ExpiresAtUtc = issued.ApiKey.ExpiresAt,
        CreatedAtUtc = issued.ApiKey.CreatedAt,
        UpdatedAtUtc = issued.ApiKey.UpdatedAt,
        RolledOverAtUtc = issued.ApiKey.RolledOverAt
    };

    public static UpdateKeysResponseDto ToUpdateKeysResponseDto(this ApiKeyDto key) => new()
    {
        Id = key.Id,
        Name = key.Name,
        KeyPreview = key.KeyPreview,
        IsActive = key.IsActive,
        ContactName = key.ContactName,
        ContactNote = key.ContactNote,
        ExpiresAtUtc = key.ExpiresAt,
        CreatedAtUtc = key.CreatedAt,
        UpdatedAtUtc = key.UpdatedAt,
        RolledOverAtUtc = key.RolledOverAt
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
        ExpiresAtUtc = issued.ApiKey.ExpiresAt,
        CreatedAtUtc = issued.ApiKey.CreatedAt,
        UpdatedAtUtc = issued.ApiKey.UpdatedAt,
        RolledOverAtUtc = issued.ApiKey.RolledOverAt
    };
}
