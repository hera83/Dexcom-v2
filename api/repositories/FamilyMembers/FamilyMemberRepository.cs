using api.Data;
using api.Data.Models;
using api.Infrastructure.Security.Interfaces;
using api.Repositories.FamilyMembers.Dtos;
using api.Repositories.FamilyMembers.Interfaces;
using api.Repositories.FamilyMembers.Mappers;
using Microsoft.EntityFrameworkCore;

namespace api.Repositories.FamilyMembers;

public class FamilyMemberRepository(ApiDbContext dbContext, ISecretProtector protector) : IFamilyMemberRepository
{
    public async Task<List<FamilyMemberDto>> GetAllInFamilyAsync(Guid apiKeyId, CancellationToken cancellationToken = default)
    {
        var members = await dbContext.FamilyMembers.AsNoTracking()
            .Where(x => x.ApiKeyId == apiKeyId)
            .OrderBy(x => x.Name)
            .Select(FamilyMemberMapper.ToDtoColumnsExpression)
            .ToListAsync(cancellationToken);
        return members.Select(x => x.ToDto(protector)).ToList();
    }

    public async Task<FamilyMemberDto?> GetInFamilyAsync(Guid apiKeyId, Guid id, CancellationToken cancellationToken = default)
    {
        var member = await dbContext.FamilyMembers.AsNoTracking()
            .Where(x => x.Id == id && x.ApiKeyId == apiKeyId)
            .Select(FamilyMemberMapper.ToDtoColumnsExpression)
            .FirstOrDefaultAsync(cancellationToken);
        return member?.ToDto(protector);
    }

    public async Task<FamilyMemberDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var member = await dbContext.FamilyMembers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(FamilyMemberMapper.ToDtoColumnsExpression)
            .FirstOrDefaultAsync(cancellationToken);
        return member?.ToDto(protector);
    }

    public async Task<FamilyMemberCredentialsDto?> GetCredentialsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var member = await dbContext.FamilyMembers.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return member?.ToCredentialsDto(protector);
    }

    // Name har collation NOCASE, så sammenligningen er uden forskel på store og små bogstaver.
    public Task<bool> NameExistsInFamilyAsync(Guid apiKeyId, string name, Guid? exceptId, CancellationToken cancellationToken = default)
    {
        var trimmed = name.Trim();
        return dbContext.FamilyMembers.AnyAsync(
            x => x.ApiKeyId == apiKeyId && x.Name == trimmed && (exceptId == null || x.Id != exceptId),
            cancellationToken);
    }

    public Task<bool> DexcomAccountExistsAsync(Guid dexcomAccountId, CancellationToken cancellationToken = default) =>
        dbContext.FamilyMembers.AnyAsync(x => x.DexcomAccountId == dexcomAccountId, cancellationToken);

    public async Task<FamilyMemberDto> CreateAsync(CreateFamilyMemberDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity(protector, DateTime.UtcNow);
        dbContext.FamilyMembers.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto(protector);
    }

    public async Task<FamilyMemberDto?> UpdateAsync(Guid id, UpdateFamilyMemberDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.FamilyMembers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        dto.ApplyTo(entity, protector, DateTime.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto(protector);
    }

    public async Task<bool> UpdateSyncStateAsync(Guid id, UpdateFamilyMemberSyncStateDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.FamilyMembers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> PostponeSyncAsync(Guid id, DateTime nextSyncAtUtc, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.FamilyMembers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        entity.NextSyncAtUtc = nextSyncAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetSessionAsync(Guid id, Guid sessionId, DateTime loginAtUtc, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.FamilyMembers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        FamilyMemberMapper.ApplySession(entity, sessionId, protector, loginAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetPassiveAsync(Guid id, FamilyMemberStatusReason reason, DateTime loginAttemptAtUtc, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.FamilyMembers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        FamilyMemberMapper.ApplyPassive(entity, reason, loginAttemptAtUtc);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<Guid>> GetDueForSyncAsync(DateTime nowUtc, DateTime passiveRetryBeforeUtc, CancellationToken cancellationToken = default) =>
        dbContext.FamilyMembers.AsNoTracking()
            .Where(x => x.ApiKey!.IsActive && (x.ApiKey.ExpiresAtUtc == null || x.ApiKey.ExpiresAtUtc > nowUtc))
            .Where(x => (x.Status == FamilyMemberStatus.Active && x.NextSyncAtUtc <= nowUtc) ||
                        (x.Status == FamilyMemberStatus.Passive && (x.LastLoginAttemptAtUtc == null || x.LastLoginAttemptAtUtc <= passiveRetryBeforeUtc)))
            .OrderBy(x => x.NextSyncAtUtc)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

    // Værdierne i GlucoseReadings slettes af databasen (cascade delete).
    public async Task<bool> DeleteInFamilyAsync(Guid apiKeyId, Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.FamilyMembers.Where(x => x.Id == id && x.ApiKeyId == apiKeyId).ExecuteDeleteAsync(cancellationToken) > 0;
}
