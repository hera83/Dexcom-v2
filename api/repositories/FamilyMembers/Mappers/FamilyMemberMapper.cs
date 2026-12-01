using System.Linq.Expressions;
using api.Data.Models;
using api.Infrastructure.Security.Interfaces;
using api.Repositories.FamilyMembers.Dtos;

namespace api.Repositories.FamilyMembers.Mappers;

public static class FamilyMemberMapper
{
    // Brugernavnet er krypteret og kan kun dekrypteres i hukommelsen. Projektionen giver derfor en FamilyMember med de
    // kolonner, FamilyMemberDto bruger (uden adgangskode og session), og ToDto laver Dto'en og dekrypterer brugernavnet.
    public static readonly Expression<Func<FamilyMember, FamilyMember>> ToDtoColumnsExpression = x => new FamilyMember
    {
        Id = x.Id,
        ApiKeyId = x.ApiKeyId,
        Name = x.Name,
        AccountNameEncrypted = x.AccountNameEncrypted,
        DexcomAccountId = x.DexcomAccountId,
        Status = x.Status,
        StatusReason = x.StatusReason,
        StatusChangedAt = x.StatusChangedAt,
        LastReadingAt = x.LastReadingAt,
        LastSyncAt = x.LastSyncAt,
        NextSyncAt = x.NextSyncAt,
        LastGapCheckAt = x.LastGapCheckAt,
        LastLoginAttemptAt = x.LastLoginAttemptAt,
        CreatedAt = x.CreatedAt,
        UpdatedAt = x.UpdatedAt
    };

    public static FamilyMemberDto ToDto(this FamilyMember entity, ISecretProtector protector) => new()
    {
        Id = entity.Id,
        ApiKeyId = entity.ApiKeyId,
        Name = entity.Name,
        AccountName = protector.TryUnprotect(entity.AccountNameEncrypted, out var accountName) ? accountName : null,
        DexcomAccountId = entity.DexcomAccountId,
        Status = entity.Status,
        StatusReason = entity.StatusReason,
        StatusChangedAt = entity.StatusChangedAt,
        LastReadingAt = entity.LastReadingAt,
        LastSyncAt = entity.LastSyncAt,
        NextSyncAt = entity.NextSyncAt,
        LastGapCheckAt = entity.LastGapCheckAt,
        LastLoginAttemptAt = entity.LastLoginAttemptAt,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

    public static FamilyMemberCredentialsDto ToCredentialsDto(this FamilyMember entity, ISecretProtector protector) => new()
    {
        Id = entity.Id,
        DexcomAccountId = entity.DexcomAccountId,
        AccountName = protector.TryUnprotect(entity.AccountNameEncrypted, out var accountName) ? accountName : null,
        Password = protector.TryUnprotect(entity.PasswordEncrypted, out var password) ? password : null,
        SessionId = entity.SessionIdEncrypted is not null &&
                    protector.TryUnprotect(entity.SessionIdEncrypted, out var session) &&
                    Guid.TryParse(session, out var sessionId)
            ? sessionId
            : null
    };

    public static FamilyMember ToEntity(this CreateFamilyMemberDto dto, ISecretProtector protector, DateTime now) => new()
    {
        ApiKeyId = dto.ApiKeyId,
        Name = dto.Name.Trim(),
        AccountNameEncrypted = protector.Protect(dto.AccountName.Trim()),
        PasswordEncrypted = protector.Protect(dto.Password),
        DexcomAccountId = dto.DexcomAccountId,
        SessionIdEncrypted = protector.Protect(dto.SessionId.ToString()),
        Status = FamilyMemberStatus.Active,
        StatusReason = null,
        StatusChangedAt = now,
        NextSyncAt = dto.NextSyncAt,
        LastLoginAttemptAt = now
    };

    public static void ApplyTo(this UpdateFamilyMemberDto dto, FamilyMember entity, ISecretProtector protector, DateTime now)
    {
        entity.Name = dto.Name.Trim();

        if (dto.AccountName is not null)
        {
            entity.AccountNameEncrypted = protector.Protect(dto.AccountName.Trim());
        }

        if (dto.Password is not null)
        {
            entity.PasswordEncrypted = protector.Protect(dto.Password);
        }

        // En ny session betyder, at Dexcom har godkendt login, så medlemmet er aktivt igen.
        if (dto.SessionId is not null)
        {
            ApplySession(entity, dto.SessionId.Value, protector, now);
        }
    }

    // Et godkendt login: ny session, og medlemmet er aktivt.
    public static void ApplySession(FamilyMember entity, Guid sessionId, ISecretProtector protector, DateTime loginAt)
    {
        entity.SessionIdEncrypted = protector.Protect(sessionId.ToString());
        entity.LastLoginAttemptAt = loginAt;
        if (entity.Status != FamilyMemberStatus.Active)
        {
            entity.Status = FamilyMemberStatus.Active;
            entity.StatusReason = null;
            entity.StatusChangedAt = loginAt;
        }
    }

    // Et afvist login: medlemmet er passivt, og sessionen er væk.
    public static void ApplyPassive(FamilyMember entity, FamilyMemberStatusReason reason, DateTime loginAttemptAt)
    {
        entity.SessionIdEncrypted = null;
        entity.LastLoginAttemptAt = loginAttemptAt;
        if (entity.Status != FamilyMemberStatus.Passive || entity.StatusReason != reason)
        {
            entity.Status = FamilyMemberStatus.Passive;
            entity.StatusReason = reason;
            entity.StatusChangedAt = loginAttemptAt;
        }
    }

    public static void ApplyTo(this UpdateFamilyMemberSyncStateDto dto, FamilyMember entity)
    {
        entity.LastReadingAt = dto.LastReadingAt;
        entity.LastSyncAt = dto.LastSyncAt;
        entity.NextSyncAt = dto.NextSyncAt;
        if (dto.LastGapCheckAt is not null)
        {
            entity.LastGapCheckAt = dto.LastGapCheckAt;
        }
    }
}
