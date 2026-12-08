using api.Data.Models;
using api.Extensions;
using api.Managers.FamilyMembers.Dtos;
using api.Managers.FamilyMembers.Interfaces;
using api.Repositories.FamilyMembers.Dtos;
using api.Repositories.FamilyMembers.Interfaces;
using api.Repositories.GlucoseReadings.Dtos;
using api.Repositories.GlucoseReadings.Interfaces;
using api.Services.Dexcom;
using api.Services.Dexcom.Dtos.General;
using api.Services.Dexcom.Dtos.Publisher;
using api.Services.Dexcom.Interfaces;

namespace api.Managers.FamilyMembers;

// Bevidst afvigelse fra services.md regel 14 (se api/.claude/CLAUDE.md): manageren fanger DexcomException med bestemte
// ErrorKind-værdier (forkert login, låst konto) og laver dem om til udfald. Alle andre Dexcom-fejl kastes videre.
// Login og session logges aldrig. Logs nævner kun medlemmets og familiens id.
public partial class FamilyMemberManager(
    IFamilyMemberRepository familyMemberRepository,
    IGlucoseReadingRepository glucoseReadingRepository,
    IDexcomService dexcomService,
    ILogger<FamilyMemberManager> logger) : IFamilyMemberManager
{
    // Dexcom Share giver højst det seneste døgn: 1440 minutter og 288 værdier (én pr. 5 minutter).
    private const int MaxMinutes = 1440;
    private const int MaxReadings = 288;
    private const int MinutesPerReading = 5;

    // En ny værdi når Share kort efter målingen. Der spørges derfor først 5 + 1 minutter efter den nyeste værdi.
    private static readonly TimeSpan ReadingInterval = TimeSpan.FromMinutes(MinutesPerReading);
    private static readonly TimeSpan UploadDelay = TimeSpan.FromMinutes(1);

    // Ventetiden, når den forventede værdi ikke er kommet: hvert 30. sekund, så klienterne får den så hurtigt som muligt, indtil
    // den nyeste værdi er 20 minutter gammel (en eller to manglende målinger). Derefter sjældnere, når sensoren eller telefonen
    // er væk, så fx et sensorskift ikke giver 120 kald i timen.
    private static readonly TimeSpan RetrySoon = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RetryLater = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan RetryRarely = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan SoonLimit = TimeSpan.FromMinutes(20);
    private static readonly TimeSpan LaterLimit = TimeSpan.FromMinutes(60);

    // Workeren må ikke hente et nyt medlem, mens Create stadig henter det første døgn.
    private static readonly TimeSpan CreateGracePeriod = TimeSpan.FromMinutes(2);

    // Huller: mere end 7,5 minutter mellem to værdier er mindst én manglende værdi. Sensorens gemte værdier kommer til
    // Share, når telefonen får forbindelse igen, dvs. lige omkring hullets slutning. Et hul tjekkes derfor kun i 3 timer
    // efter, at det sluttede, så et hul, der aldrig bliver fyldt (fx sensorskift), ikke giver store kald hele døgnet.
    private static readonly TimeSpan MaxWindow = TimeSpan.FromMinutes(MaxMinutes);
    private static readonly TimeSpan GapThreshold = TimeSpan.FromMinutes(7.5);
    private static readonly TimeSpan GapRecheckWindow = TimeSpan.FromHours(3);

    // Ventetid efter en Dexcom-fejl, der ikke er login eller "Dexcom nede".
    private static readonly TimeSpan FailedRetry = TimeSpan.FromMinutes(5);

    public async Task<CreateMemberResultDto> CreateAsync(Guid apiKeyId, CreateMemberDto dto, CancellationToken cancellationToken = default)
    {
        // Navnet tjekkes først, så et optaget navn aldrig koster et login hos Dexcom.
        var name = dto.Name.Trim();
        if (await familyMemberRepository.NameExistsInFamilyAsync(apiKeyId, name, exceptId: null, cancellationToken))
        {
            return new CreateMemberResultDto { Result = CreateMemberResult.NameAlreadyExists };
        }

        var accountName = dto.AccountName.Trim();
        var (accountId, accountFailure) = await TryLoginAsync(() => dexcomService.AuthenticatePublisherAccountAsync(
            new AuthenticatePublisherAccountRequestDto { AccountName = accountName, Password = dto.Password }, cancellationToken));
        if (accountFailure is not null)
        {
            logger.LogWarning("Dexcom login failed for a new member in family {FamilyId}: {Reason}", apiKeyId, accountFailure);
            return new CreateMemberResultDto { Result = ToCreateResult(accountFailure.Value) };
        }

        // Tjekkes før login trin 2, så en konto, der allerede er medlem, kun koster ét kald.
        if (await familyMemberRepository.DexcomAccountExistsAsync(accountId, cancellationToken))
        {
            return new CreateMemberResultDto { Result = CreateMemberResult.DexcomAccountAlreadyMember };
        }

        var (sessionId, sessionFailure) = await TryLoginAsync(() => dexcomService.LoginPublisherAccountByIdAsync(
            new LoginPublisherAccountByIdRequestDto { AccountId = accountId, Password = dto.Password }, cancellationToken));
        if (sessionFailure is not null)
        {
            logger.LogWarning("Dexcom login failed for a new member in family {FamilyId}: {Reason}", apiKeyId, sessionFailure);
            return new CreateMemberResultDto { Result = ToCreateResult(sessionFailure.Value) };
        }

        var member = await familyMemberRepository.CreateAsync(new CreateFamilyMemberDto
        {
            ApiKeyId = apiKeyId,
            Name = name,
            AccountName = accountName,
            Password = dto.Password,
            DexcomAccountId = accountId,
            SessionId = sessionId,
            NextSyncAtUtc = DateTime.UtcNow + CreateGracePeriod
        }, cancellationToken);
        logger.LogInformation("Family member {MemberId} created in family {FamilyId}", member.Id, apiKeyId);

        var imported = await TryFetchAfterLoginAsync(member.Id, sessionId, lastReadingAtUtc: null, cancellationToken);
        return new CreateMemberResultDto
        {
            Result = CreateMemberResult.Success,
            Member = await familyMemberRepository.GetByIdAsync(member.Id, cancellationToken) ?? member,
            ImportedReadings = imported
        };
    }

    public async Task<UpdateMemberResultDto> UpdateAsync(Guid apiKeyId, Guid id, UpdateMemberDto dto, CancellationToken cancellationToken = default)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(apiKeyId, id, cancellationToken);
        if (member is null)
        {
            return new UpdateMemberResultDto { Result = UpdateMemberResult.NotFound };
        }

        var name = dto.Name.Trim();
        if (await familyMemberRepository.NameExistsInFamilyAsync(apiKeyId, name, exceptId: id, cancellationToken))
        {
            return new UpdateMemberResultDto { Result = UpdateMemberResult.NameAlreadyExists };
        }

        // Kun felter uden login: intet kald til Dexcom.
        var updated = await familyMemberRepository.UpdateAsync(id, new UpdateFamilyMemberDto { Name = name }, cancellationToken);
        return updated is null
            ? new UpdateMemberResultDto { Result = UpdateMemberResult.NotFound }
            : new UpdateMemberResultDto { Result = UpdateMemberResult.Success, Member = updated };
    }

    public async Task<UpdateMemberLoginResultDto> UpdateLoginAsync(Guid apiKeyId, Guid id, UpdateMemberLoginDto dto, CancellationToken cancellationToken = default)
    {
        var member = await familyMemberRepository.GetInFamilyAsync(apiKeyId, id, cancellationToken);
        if (member is null)
        {
            return new UpdateMemberLoginResultDto { Result = UpdateMemberLoginResult.NotFound };
        }

        var accountName = string.IsNullOrWhiteSpace(dto.AccountName) ? null : dto.AccountName.Trim();
        var password = dto.Password;

        // Nyt brugernavn: login trin 1, og kontoen skal være den samme, så værdierne altid hører til den rigtige konto.
        if (accountName is not null)
        {
            var (accountId, accountFailure) = await TryLoginAsync(() => dexcomService.AuthenticatePublisherAccountAsync(
                new AuthenticatePublisherAccountRequestDto { AccountName = accountName, Password = password }, cancellationToken));
            if (accountFailure is not null)
            {
                logger.LogWarning("Dexcom login failed for family member {MemberId}: {Reason}", id, accountFailure);
                return new UpdateMemberLoginResultDto { Result = ToUpdateLoginResult(accountFailure.Value) };
            }

            if (accountId != member.DexcomAccountId)
            {
                return new UpdateMemberLoginResultDto { Result = UpdateMemberLoginResult.DifferentDexcomAccount };
            }
        }

        // Login trin 2 med det gemte konto-id. Det virker, også selv om det gemte brugernavn ikke kan dekrypteres.
        var (sessionId, sessionFailure) = await TryLoginAsync(() => dexcomService.LoginPublisherAccountByIdAsync(
            new LoginPublisherAccountByIdRequestDto { AccountId = member.DexcomAccountId, Password = password }, cancellationToken));
        if (sessionFailure is not null)
        {
            logger.LogWarning("Dexcom login failed for family member {MemberId}: {Reason}", id, sessionFailure);
            return new UpdateMemberLoginResultDto { Result = ToUpdateLoginResult(sessionFailure.Value) };
        }

        // Navnet ændres ikke her. Repositoriet skal have det med, så det nuværende navn sendes uændret.
        var updated = await familyMemberRepository.UpdateAsync(id, new UpdateFamilyMemberDto
        {
            Name = member.Name,
            AccountName = accountName,
            Password = password,
            SessionId = sessionId
        }, cancellationToken);
        if (updated is null)
        {
            return new UpdateMemberLoginResultDto { Result = UpdateMemberLoginResult.NotFound };
        }

        logger.LogInformation("Family member {MemberId} logged in to Dexcom again via new login (was {Status})", id, member.Status);
        var imported = await TryFetchAfterLoginAsync(id, sessionId, updated.LastReadingAtUtc, cancellationToken);
        return new UpdateMemberLoginResultDto
        {
            Result = UpdateMemberLoginResult.Success,
            Member = await familyMemberRepository.GetByIdAsync(id, cancellationToken) ?? updated,
            ImportedReadings = imported
        };
    }

    public Task<List<Guid>> GetDueForSyncAsync(SyncSettingsDto settings, CancellationToken cancellationToken = default)
    {
        var nowUtc = DateTime.UtcNow;
        return familyMemberRepository.GetDueForSyncAsync(nowUtc, nowUtc - settings.PassiveRetryInterval, cancellationToken);
    }

    public async Task<SyncResult> SyncAsync(Guid memberId, SyncSettingsDto settings, CancellationToken cancellationToken = default)
    {
        var member = await familyMemberRepository.GetByIdAsync(memberId, cancellationToken);
        var credentials = await familyMemberRepository.GetCredentialsAsync(memberId, cancellationToken);
        if (member is null || credentials is null)
        {
            return SyncResult.NotFound;
        }

        try
        {
            // Passivt medlem: ét automatisk login-forsøg. Lykkes det, er medlemmet aktivt igen og hentes med det samme.
            if (member.Status == FamilyMemberStatus.Passive)
            {
                var reactivated = await LoginWithStoredCredentialsAsync(member, credentials, cancellationToken);
                if (reactivated is null)
                {
                    return SyncResult.Passive;
                }

                logger.LogInformation("Family member {MemberId} is active again after an automatic login", memberId);
                await FetchForSyncAsync(member, reactivated.Value, settings, cancellationToken);
                return SyncResult.Synced;
            }

            // Aktivt medlem: genbrug sessionen. Der logges kun ind, når der ingen session er, eller den er udløbet.
            var sessionId = credentials.SessionId ?? await LoginWithStoredCredentialsAsync(member, credentials, cancellationToken);
            if (sessionId is null)
            {
                return SyncResult.Passive;
            }

            try
            {
                await FetchForSyncAsync(member, sessionId.Value, settings, cancellationToken);
            }
            catch (DexcomException ex) when (ex.ErrorKind == DexcomErrorKind.SessionExpired)
            {
                // Udløbet session: log ind én gang, og prøv kaldet én gang til.
                logger.LogInformation("Dexcom session for family member {MemberId} expired. Logging in again", memberId);
                var renewed = await LoginWithStoredCredentialsAsync(member, credentials, cancellationToken);
                if (renewed is null)
                {
                    return SyncResult.Passive;
                }

                await FetchForSyncAsync(member, renewed.Value, settings, cancellationToken);
            }

            return SyncResult.Synced;
        }
        catch (DexcomException ex) when (ex.ErrorKind == DexcomErrorKind.Unavailable)
        {
            logger.LogWarning("Dexcom is unavailable while syncing family member {MemberId} (status {StatusCode})", memberId, (int)ex.StatusCode);
            return SyncResult.DexcomUnavailable;
        }
        catch (DexcomException ex)
        {
            // Et passivt medlem vælges ud fra sidste login-forsøg og ikke NextSyncAtUtc, så forsøget skal registreres,
            // ellers prøves det igen ved hvert gennemløb. Årsagen er uændret.
            if (member.Status == FamilyMemberStatus.Passive)
            {
                await familyMemberRepository.SetPassiveAsync(memberId,
                    member.StatusReason ?? FamilyMemberStatusReason.InvalidCredentials, DateTime.UtcNow, cancellationToken);
            }

            var nextSyncAtUtc = DateTime.UtcNow + FailedRetry;
            await familyMemberRepository.PostponeSyncAsync(memberId, nextSyncAtUtc, cancellationToken);
            logger.LogWarning("Family sync for member {MemberId} failed: {ErrorKind} {DexcomCode}. Next try {NextSyncAtUtc:u}",
                memberId, ex.ErrorKind, ex.DexcomCode, nextSyncAtUtc);
            return SyncResult.Failed;
        }
    }

    public async Task<MemberValuesDto?> GetValuesAsync(Guid apiKeyId, Guid memberId, GetValuesDto dto, CancellationToken cancellationToken = default)
    {
        if (await familyMemberRepository.GetInFamilyAsync(apiKeyId, memberId, cancellationToken) is null)
        {
            return null;
        }

        var readings = await glucoseReadingRepository.GetByMemberAsync(memberId, dto.FromUtc, dto.ToUtc, cancellationToken);
        return new MemberValuesDto { FromUtc = dto.FromUtc, ToUtc = dto.ToUtc, Readings = readings };
    }

    public async Task<MemberStatisticsDto?> GetStatisticsAsync(Guid apiKeyId, Guid memberId, GetStatisticsDto dto, CancellationToken cancellationToken = default)
    {
        if (await familyMemberRepository.GetInFamilyAsync(apiKeyId, memberId, cancellationToken) is null)
        {
            return null;
        }

        // Grænserne i mmol/L laves om til de heltal i mg/dL, der vises som Low-High, så databasen kan tælle.
        var counts = await glucoseReadingRepository.GetStatisticsAsync(memberId, dto.FromUtc, dto.ToUtc,
            GlucoseUnitHelper.LowestMgdlAtOrAbove(dto.Low), GlucoseUnitHelper.HighestMgdlAtOrBelow(dto.High), cancellationToken);

        // Mulige værdier: én pr. 5 minutter, men kun frem til nu.
        var nowUtc = DateTime.UtcNow;
        var end = dto.ToUtc < nowUtc ? dto.ToUtc : nowUtc;
        var expectedUtc = end > dto.FromUtc ? (int)((end - dto.FromUtc).TotalMinutes / MinutesPerReading) : 0;

        var result = new MemberStatisticsDto
        {
            FromUtc = dto.FromUtc,
            ToUtc = dto.ToUtc,
            Low = dto.Low,
            High = dto.High,
            ReadingCount = counts.Count,
            ExpectedReadingCount = expectedUtc
        };
        if (counts.Count == 0 || counts.Minimum is null || counts.Maximum is null)
        {
            return result;
        }

        // Procenterne regnes ud fra antallet af værdier, hvor hver værdi tæller 5 minutter. Spredningen er for alle værdier.
        double count = counts.Count;
        var meanMgdl = counts.Sum / count;
        var sdMgdl = Math.Sqrt(Math.Max(0, counts.SumOfSquares / count - meanMgdl * meanMgdl));
        var mgdlPerMmol = (double)GlucoseUnitHelper.MgdlPerMmol;

        // GMI (estimeret HbA1c) i %: 3,31 + 0,02392 × gennemsnit i mg/dL. I mmol/mol (IFCC): (% − 2,15) × 10,929.
        var gmiPercent = 3.31 + 0.02392 * meanMgdl;

        result.CoveragePercent = expectedUtc > 0 ? Round1(Math.Min(100, count * 100 / expectedUtc)) : null;
        result.InRangePercent = Round1(counts.InRange * 100 / count);
        result.BelowRangePercent = Round1(counts.BelowRange * 100 / count);
        result.AboveRangePercent = Round1(counts.AboveRange * 100 / count);
        result.Average = Round1(meanMgdl / mgdlPerMmol);
        result.StandardDeviation = Round1(sdMgdl / mgdlPerMmol);
        result.Minimum = GlucoseUnitHelper.ToMmol(counts.Minimum.Value);
        result.Maximum = GlucoseUnitHelper.ToMmol(counts.Maximum.Value);
        result.CoefficientOfVariationPercent = Round1(sdMgdl * 100 / meanMgdl);
        result.GmiPercent = Round1(gmiPercent);
        result.GmiMmolPerMol = Round1((gmiPercent - 2.15) * 10.929);
        return result;
    }

    private static decimal Round1(double value) => GlucoseUnitHelper.OneDecimal((decimal)value);

    // Login trin 2 med det gemte konto-id (ét kald). Afvises det, eller kan det gemte login ikke læses, bliver medlemmet
    // passivt uden flere forsøg. Giver den nye session, eller null.
    private async Task<Guid?> LoginWithStoredCredentialsAsync(FamilyMemberDto member, FamilyMemberCredentialsDto credentials, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        if (credentials.Password is null)
        {
            await familyMemberRepository.SetPassiveAsync(member.Id, FamilyMemberStatusReason.CredentialsUnreadable, nowUtc, cancellationToken);
            logger.LogWarning("The stored Dexcom login for family member {MemberId} cannot be decrypted (Family:EncryptionKey changed?). The member is passive",
                member.Id);
            return null;
        }

        var (sessionId, failure) = await TryLoginAsync(() => dexcomService.LoginPublisherAccountByIdAsync(
            new LoginPublisherAccountByIdRequestDto { AccountId = member.DexcomAccountId, Password = credentials.Password }, cancellationToken));
        if (failure is not null)
        {
            await familyMemberRepository.SetPassiveAsync(member.Id, failure.Value, nowUtc, cancellationToken);
            logger.LogWarning("Dexcom login failed for family member {MemberId}: {Reason}. The member is passive", member.Id, failure);
            return null;
        }

        await familyMemberRepository.SetSessionAsync(member.Id, sessionId, nowUtc, cancellationToken);
        return sessionId;
    }

    // Hulsøgningen sker højst én gang pr. GapCheckInterval og koster ikke et ekstra kald: findes der et hul, starter
    // det almindelige kald bare ved hullet i stedet for ved den nyeste værdi.
    private async Task FetchForSyncAsync(FamilyMemberDto member, Guid sessionId, SyncSettingsDto settings, CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        DateTime? gapStartUtc = null;
        DateTime? gapCheckedAtUtc = null;
        if (member.LastGapCheckAtUtc is null || nowUtc - member.LastGapCheckAtUtc.Value >= settings.GapCheckInterval)
        {
            gapCheckedAtUtc = nowUtc;
            var timestampsUtc = await glucoseReadingRepository.GetTimestampsSinceAsync(member.Id, nowUtc - MaxWindow, cancellationToken);
            gapStartUtc = FindOldestGapStart(timestampsUtc, nowUtc);
        }

        await FetchAsync(member.Id, sessionId, member.LastReadingAtUtc, gapStartUtc, gapCheckedAtUtc, cancellationToken);
    }

    // Tidspunktet før det ældste hul, der sluttede inden for GapRecheckWindow, eller null. Tidspunkterne er sorteret.
    private static DateTime? FindOldestGapStart(List<DateTime> timestampsUtc, DateTime nowUtc)
    {
        for (var i = 1; i < timestampsUtc.Count; i++)
        {
            if (timestampsUtc[i] - timestampsUtc[i - 1] > GapThreshold && nowUtc - timestampsUtc[i] <= GapRecheckWindow)
            {
                return timestampsUtc[i - 1];
            }
        }

        return null;
    }

    // Lige efter et godkendt login: fejler hentningen (fx Dexcom nede), er medlemmet stadig gemt, og workeren henter senere.
    private async Task<int> TryFetchAfterLoginAsync(Guid memberId, Guid sessionId, DateTime? lastReadingAtUtc, CancellationToken cancellationToken)
    {
        try
        {
            return await FetchAsync(memberId, sessionId, lastReadingAtUtc, gapStartUtc: null, gapCheckedAtUtc: null, cancellationToken);
        }
        catch (DexcomException ex)
        {
            logger.LogWarning("Fetching glucose values for family member {MemberId} after login failed: {ErrorKind}. The worker will try again",
                memberId, ex.ErrorKind);
            return 0;
        }
    }

    // Ét kald, der dækker tiden siden den nyeste gemte værdi eller et hul (højst et døgn), og så få værdier som muligt.
    private async Task<int> FetchAsync(
        Guid memberId,
        Guid sessionId,
        DateTime? lastReadingAtUtc,
        DateTime? gapStartUtc,
        DateTime? gapCheckedAtUtc,
        CancellationToken cancellationToken)
    {
        var nowUtc = DateTime.UtcNow;
        var windowStartUtc = gapStartUtc is not null && (lastReadingAtUtc is null || gapStartUtc < lastReadingAtUtc) ? gapStartUtc : lastReadingAtUtc;
        var minutes = GetMinutes(windowStartUtc, nowUtc);
        var maxCount = GetMaxCount(minutes);

        var values = await dexcomService.ReadPublisherLatestGlucoseValuesAsync(sessionId,
            new ReadPublisherLatestGlucoseValuesRequestDto { Minutes = minutes, MaxCount = maxCount }, cancellationToken);
        var readings = values
            .Select(x => new CreateGlucoseReadingDto { TimestampUtc = x.WallTime.UtcDateTime, ValueMgdl = x.Value, Trend = x.Trend.ToString() })
            .ToList();
        var added = await glucoseReadingRepository.AddMissingAsync(memberId, readings, cancellationToken);

        var newestUtc = readings.Count == 0 ? lastReadingAtUtc : Max(lastReadingAtUtc, readings.Max(x => x.TimestampUtc));
        var nextSyncAtUtc = GetNextSyncAt(newestUtc, nowUtc);
        await familyMemberRepository.UpdateSyncStateAsync(memberId, new UpdateFamilyMemberSyncStateDto
        {
            LastReadingAtUtc = newestUtc,
            LastSyncAtUtc = nowUtc,
            NextSyncAtUtc = nextSyncAtUtc,
            LastGapCheckAtUtc = gapCheckedAtUtc
        }, cancellationToken);

        logger.LogInformation(
            "Family sync {MemberId}: asked for {Minutes} minutes and {MaxCount} values{GapFill:l}, got {Received}, {Added} new, next sync {NextSyncAtUtc:u}",
            memberId, minutes, maxCount, windowStartUtc != lastReadingAtUtc ? " (gap fill)" : string.Empty, readings.Count, added, nextSyncAtUtc);
        return added;
    }

    // Minutter siden den nyeste gemte værdi + 1, så den nyeste værdi altid er med. Uden værdier hentes hele døgnet.
    private static int GetMinutes(DateTime? lastReadingAtUtc, DateTime nowUtc) =>
        lastReadingAtUtc is null
            ? MaxMinutes
            : Math.Clamp((int)Math.Ceiling((nowUtc - lastReadingAtUtc.Value).TotalMinutes) + 1, 1, MaxMinutes);

    // Én værdi pr. 5 minutter i perioden + 1, højst et døgn.
    private static int GetMaxCount(int minutes) =>
        Math.Clamp((int)Math.Ceiling(minutes / (double)MinutesPerReading) + 1, 1, MaxReadings);

    // Næste kald: når den næste værdi forventes. Er den forsinket, spørges der sjældnere, jo længere tid der er gået.
    private static DateTime GetNextSyncAt(DateTime? newestUtc, DateTime nowUtc)
    {
        if (newestUtc is null)
        {
            return nowUtc + RetryRarely;
        }

        var expectedUtc = newestUtc.Value + ReadingInterval + UploadDelay;
        if (expectedUtc > nowUtc)
        {
            return expectedUtc;
        }

        var age = nowUtc - newestUtc.Value;
        return nowUtc + (age < SoonLimit ? RetrySoon : age < LaterLimit ? RetryLater : RetryRarely);
    }

    // Forkert login og låst konto er forventede udfald og bliver en årsag. Alle andre Dexcom-fejl kastes videre.
    private static async Task<(Guid Id, FamilyMemberStatusReason? Failure)> TryLoginAsync(Func<Task<Guid>> login)
    {
        try
        {
            return (await login(), null);
        }
        catch (DexcomException ex) when (ex.ErrorKind == DexcomErrorKind.InvalidCredentials)
        {
            return (Guid.Empty, FamilyMemberStatusReason.InvalidCredentials);
        }
        catch (DexcomException ex) when (ex.ErrorKind == DexcomErrorKind.AccountLocked)
        {
            return (Guid.Empty, FamilyMemberStatusReason.AccountLocked);
        }
    }

    private static CreateMemberResult ToCreateResult(FamilyMemberStatusReason failure) =>
        failure == FamilyMemberStatusReason.AccountLocked ? CreateMemberResult.DexcomAccountLocked : CreateMemberResult.DexcomAccountNotFound;

    private static UpdateMemberLoginResult ToUpdateLoginResult(FamilyMemberStatusReason failure) =>
        failure == FamilyMemberStatusReason.AccountLocked ? UpdateMemberLoginResult.DexcomAccountLocked : UpdateMemberLoginResult.DexcomAccountNotFound;

    private static DateTime? Max(DateTime? a, DateTime b) => a is null || b > a ? b : a;
}
