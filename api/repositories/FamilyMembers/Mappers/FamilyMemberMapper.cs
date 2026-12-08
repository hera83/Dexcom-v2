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
        StatusChangedAtUtc = x.StatusChangedAtUtc,
        LastReadingAtUtc = x.LastReadingAtUtc,
        LastSyncAtUtc = x.LastSyncAtUtc,
        NextSyncAtUtc = x.NextSyncAtUtc,
        LastGapCheckAtUtc = x.LastGapCheckAtUtc,
        LastLoginAttemptAtUtc = x.LastLoginAttemptAtUtc,
        CreatedAtUtc = x.CreatedAtUtc,
        UpdatedAtUtc = x.UpdatedAtUtc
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
        StatusChangedAtUtc = entity.StatusChangedAtUtc,
        LastReadingAtUtc = entity.LastReadingAtUtc,
        LastSyncAtUtc = entity.LastSyncAtUtc,
        NextSyncAtUtc = entity.NextSyncAtUtc,
        LastGapCheckAtUtc = entity.LastGapCheckAtUtc,
        LastLoginAttemptAtUtc = entity.LastLoginAttemptAtUtc,
        CreatedAtUtc = entity.CreatedAtUtc,
        UpdatedAtUtc = entity.UpdatedAtUtc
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

    public static FamilyMember ToEntity(this CreateFamilyMemberDto dto, ISecretProtector protector, DateTime nowUtc) => new()
    {
        ApiKeyId = dto.ApiKeyId,
        Name = dto.Name.Trim(),
        AccountNameEncrypted = protector.Protect(dto.AccountName.Trim()),
        PasswordEncrypted = protector.Protect(dto.Password),
        DexcomAccountId = dto.DexcomAccountId,
        SessionIdEncrypted = protector.Protect(dto.SessionId.ToString()),
        Status = FamilyMemberStatus.Active,
        StatusReason = null,
        StatusChangedAtUtc = nowUtc,
        NextSyncAtUtc = dto.NextSyncAtUtc,
        LastLoginAttemptAtUtc = nowUtc
    };

    public static void ApplyTo(this UpdateFamilyMemberDto dto, FamilyMember entity, ISecretProtector protector, DateTime nowUtc)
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
            ApplySession(entity, dto.SessionId.Value, protector, nowUtc);
        }
    }

    // Et godkendt login: ny session, og medlemmet er aktivt.
    public static void ApplySession(FamilyMember entity, Guid sessionId, ISecretProtector protector, DateTime loginAtUtc)
    {
        entity.SessionIdEncrypted = protector.Protect(sessionId.ToString());
        entity.LastLoginAttemptAtUtc = loginAtUtc;
        if (entity.Status != FamilyMemberStatus.Active)
        {
            entity.Status = FamilyMemberStatus.Active;
            entity.StatusReason = null;
            entity.StatusChangedAtUtc = loginAtUtc;
        }
    }

    // Et afvist login: medlemmet er passivt, og sessionen er væk.
    public static void ApplyPassive(FamilyMember entity, FamilyMemberStatusReason reason, DateTime loginAttemptAtUtc)
    {
        entity.SessionIdEncrypted = null;
        entity.LastLoginAttemptAtUtc = loginAttemptAtUtc;
        if (entity.Status != FamilyMemberStatus.Passive || entity.StatusReason != reason)
        {
            entity.Status = FamilyMemberStatus.Passive;
            entity.StatusReason = reason;
            entity.StatusChangedAtUtc = loginAttemptAtUtc;
        }
    }

    public static void ApplyTo(this UpdateFamilyMemberSyncStateDto dto, FamilyMember entity)
    {
        entity.LastReadingAtUtc = dto.LastReadingAtUtc;
        entity.LastSyncAtUtc = dto.LastSyncAtUtc;
        entity.NextSyncAtUtc = dto.NextSyncAtUtc;
        if (dto.LastGapCheckAtUtc is not null)
        {
            entity.LastGapCheckAtUtc = dto.LastGapCheckAtUtc;
        }
    }
}
