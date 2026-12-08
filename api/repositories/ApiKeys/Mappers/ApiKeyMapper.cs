using System.Linq.Expressions;
using api.Data.Models;
using api.Repositories.ApiKeys.Dtos;

namespace api.Repositories.ApiKeys.Mappers;

public static class ApiKeyMapper
{
    public static readonly Expression<Func<ApiKey, ApiKeyDto>> ToDtoExpression = x => new ApiKeyDto
    {
        Id = x.Id,
        Name = x.Name,
        KeyPreview = x.KeyPreview,
        IsActive = x.IsActive,
        ContactName = x.ContactName,
        ContactNote = x.ContactNote,
        ExpiresAtUtc = x.ExpiresAtUtc,
        RolledOverAtUtc = x.RolledOverAtUtc,
        CreatedAtUtc = x.CreatedAtUtc,
        UpdatedAtUtc = x.UpdatedAtUtc
    };

    private static readonly Func<ApiKey, ApiKeyDto> CompiledToDto = ToDtoExpression.Compile();

    public static ApiKeyDto ToDto(this ApiKey entity) => CompiledToDto(entity);

    public static ApiKey ToEntity(this CreateApiKeyDto dto, string keyHash, string keyPreview) => new()
    {
        Name = dto.Name,
        KeyHash = keyHash,
        KeyPreview = keyPreview,
        ContactName = dto.ContactName,
        ContactNote = dto.ContactNote,
        ExpiresAtUtc = dto.ExpiresAtUtc
    };

    public static void ApplyTo(this UpdateApiKeyDto dto, ApiKey entity)
    {
        entity.Name = dto.Name;
        entity.IsActive = dto.IsActive;
        entity.ContactName = dto.ContactName;
        entity.ContactNote = dto.ContactNote;
        entity.ExpiresAtUtc = dto.ExpiresAtUtc;
    }
}
