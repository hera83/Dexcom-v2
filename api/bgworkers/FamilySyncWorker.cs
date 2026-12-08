using api.Managers.FamilyMembers.Dtos;
using api.Managers.FamilyMembers.Interfaces;

namespace api.BgWorkers;

// Holder familiemedlemmernes glukoseværdier i app.db opdaterede. Hvert medlem har sit eget næste tidspunkt (NextSyncAtUtc), som
// FamilyMemberManager beregner ud fra den nyeste værdi, så Dexcom kun kaldes, når der kan være en ny værdi (én pr. 5 minutter).
// Medlemmerne tages ét ad gangen, aldrig parallelt, for at skåne Dexcom. Se managers/FamilyMembers/Documents/FamilyMembers.md.
public class FamilySyncWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<FamilySyncWorker> logger) : BackgroundService
{
    // Når Dexcom er nede eller begrænser kaldene, holdes der pause med alle kald.
    private static readonly TimeSpan UnavailablePause = TimeSpan.FromMinutes(5);

    // Et medlem, hvis hentning fejlede uventet (fx i databasen), springes over så længe, så Dexcom ikke kaldes hvert gennemløb.
    private static readonly TimeSpan UnexpectedFailurePause = TimeSpan.FromMinutes(5);

    private readonly Dictionary<Guid, DateTime> skipUntilUtc = [];
    private DateTime pausedUntilUtc = DateTime.MinValue;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Kort interval, så et genforsøg om 30 sekunder ikke bliver til 60. Et gennemløb uden medlemmer, der skal hentes,
        // er kun én forespørgsel i app.db.
        var interval = TimeSpan.FromSeconds(Math.Max(5, configuration.GetValue("Family:WorkerIntervalSeconds", 5)));
        using var timer = new PeriodicTimer(interval);
        try
        {
            do
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Forventet ved nedlukning.
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker} failed", nameof(FamilySyncWorker));
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // WaitForNextTickAsync kaster, når stoppingToken annulleres.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        if (DateTime.UtcNow < pausedUntilUtc)
        {
            return;
        }

        var settings = ReadSettings();
        List<Guid> due;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            due = await scope.ServiceProvider.GetRequiredService<IFamilyMemberManager>().GetDueForSyncAsync(settings, stoppingToken);
        }

        foreach (var memberId in due)
        {
            if (skipUntilUtc.TryGetValue(memberId, out var untilUtc) && DateTime.UtcNow < untilUtc)
            {
                continue;
            }

            try
            {
                // Ét scope pr. medlem, så en fejl hos ét medlem ikke efterlader en DbContext med ændringer til det næste.
                await using var scope = scopeFactory.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<IFamilyMemberManager>().SyncAsync(memberId, settings, stoppingToken);
                skipUntilUtc.Remove(memberId);

                if (result == SyncResult.DexcomUnavailable)
                {
                    pausedUntilUtc = DateTime.UtcNow + UnavailablePause;
                    logger.LogWarning("Dexcom is unavailable. Family sync pauses all calls until {PausedUntil:u}", pausedUntilUtc);
                    return;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var retryAtUtc = DateTime.UtcNow + UnexpectedFailurePause;
                skipUntilUtc[memberId] = retryAtUtc;
                logger.LogError(ex, "Family sync failed for member {MemberId}. Skipping the member until {RetryAt:u}", memberId, retryAtUtc);
            }
        }

        // Ryd op i medlemmer, der ikke springes over mere (fx slettede medlemmer).
        var nowUtc = DateTime.UtcNow;
        foreach (var expired in skipUntilUtc.Where(x => x.Value <= nowUtc).Select(x => x.Key).ToList())
        {
            skipUntilUtc.Remove(expired);
        }
    }

    // Læses ved hvert gennemløb, så ændringer i konfigurationen slår igennem uden genstart.
    private SyncSettingsDto ReadSettings() => new()
    {
        PassiveRetryInterval = TimeSpan.FromMinutes(Math.Max(1, configuration.GetValue("Family:PassiveRetryMinutes", 360))),
        GapCheckInterval = TimeSpan.FromMinutes(Math.Max(1, configuration.GetValue("Family:GapCheckIntervalMinutes", 60)))
    };
}
