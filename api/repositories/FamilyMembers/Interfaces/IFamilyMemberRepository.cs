using api.Data.Models;
using api.Repositories.FamilyMembers.Dtos;

namespace api.Repositories.FamilyMembers.Interfaces;

public interface IFamilyMemberRepository
{
    /// <summary>Familiens medlemmer sorteret efter navn.</summary>
    Task<List<FamilyMemberDto>> GetAllInFamilyAsync(Guid apiKeyId, CancellationToken cancellationToken = default);

    /// <summary>Ét medlem i familien, eller null, hvis det ikke findes eller hører til en anden familie.</summary>
    Task<FamilyMemberDto?> GetInFamilyAsync(Guid apiKeyId, Guid id, CancellationToken cancellationToken = default);

    /// <summary>Ét medlem uanset familie, eller null. Til manager og worker, aldrig direkte fra en controller.</summary>
    Task<FamilyMemberDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Det dekrypterede login og den seneste session, eller null, hvis medlemmet ikke findes.</summary>
    Task<FamilyMemberCredentialsDto?> GetCredentialsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Om familien har et andet medlem med navnet (uden forskel på store og små bogstaver for a-z).</summary>
    Task<bool> NameExistsInFamilyAsync(Guid apiKeyId, string name, Guid? exceptId, CancellationToken cancellationToken = default);

    /// <summary>Om Dexcom-kontoen allerede er medlem af en familie.</summary>
    Task<bool> DexcomAccountExistsAsync(Guid dexcomAccountId, CancellationToken cancellationToken = default);

    Task<FamilyMemberDto> CreateAsync(CreateFamilyMemberDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter navnet og evt. login og session. Den opdaterede række, eller null, hvis medlemmet ikke findes.</summary>
    Task<FamilyMemberDto?> UpdateAsync(Guid id, UpdateFamilyMemberDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer resultatet af en hentning fra Dexcom. false, hvis medlemmet ikke findes.</summary>
    Task<bool> UpdateSyncStateAsync(Guid id, UpdateFamilyMemberSyncStateDto dto, CancellationToken cancellationToken = default);

    /// <summary>Udskyder næste hentning, fx efter en fejl. false, hvis medlemmet ikke findes.</summary>
    Task<bool> PostponeSyncAsync(Guid id, DateTime nextSyncAtUtc, CancellationToken cancellationToken = default);

    /// <summary>Gemmer en ny session efter et godkendt login, og medlemmet bliver aktivt. false, hvis medlemmet ikke findes.</summary>
    Task<bool> SetSessionAsync(Guid id, Guid sessionId, DateTime loginAtUtc, CancellationToken cancellationToken = default);

    /// <summary>Gør medlemmet passivt efter et afvist login og sletter sessionen. false, hvis medlemmet ikke findes.</summary>
    Task<bool> SetPassiveAsync(Guid id, FamilyMemberStatusReason reason, DateTime loginAttemptAtUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Id'erne på medlemmer, der skal hentes nu: aktive med NextSyncAtUtc til og med nowUtc og passive, hvis sidste login-forsøg
    /// er fra før passiveRetryBeforeUtc. Kun medlemmer, hvis nøgle er aktiv og ikke udløbet. Sorteret efter NextSyncAtUtc.
    /// </summary>
    Task<List<Guid>> GetDueForSyncAsync(DateTime nowUtc, DateTime passiveRetryBeforeUtc, CancellationToken cancellationToken = default);

    /// <summary>Sletter medlemmet og dets værdier. false, hvis det ikke findes i familien.</summary>
    Task<bool> DeleteInFamilyAsync(Guid apiKeyId, Guid id, CancellationToken cancellationToken = default);
}
