using api.Extensions;
using api.Managers.FamilyMembers.Dtos;
using api.Services.Dexcom.Dtos.Publisher;

namespace api.Dtos.Follow;

public static class FollowMapper
{
    public static GetFollowersFollowResponseDto ToGetFollowersFollowResponseDto(this ListPublisherAccountSubscriptionsResponseDto follower) => new()
    {
        ContactId = follower.ContactId,
        ContactName = follower.ContactName,
        DisplayName = follower.DisplayName,
        IsEnabled = follower.IsEnabled,
        State = follower.State,
        IsMonitoringSessionActive = follower.IsMonitoringSessionActive,
        Permissions = follower.Permissions,
        SubscriptionId = follower.SubscriptionId,
        CreatedAtUtc = follower.DateTimeCreated?.UtcDateTime,
        ModifiedAtUtc = follower.DateTimeModified?.UtcDateTime,
        InviteExpiresAtUtc = follower.InviteExpires?.UtcDateTime
    };

    public static InviteFollowerDto ToInviteFollowerDto(this InviteFollowRequestDto request) => new()
    {
        ContactName = request.ContactName,
        EmailAddress = request.EmailAddress,
        DisplayName = request.DisplayName,
        AlertSettings = request.Alerts.ToAlertSettingsDto()
    };

    public static InviteFollowResponseDto ToInviteFollowResponseDto(this InviteFollowerResultDto result) => new()
    {
        ContactId = result.ContactId,
        SubscriptionId = result.SubscriptionId,
        ContactName = result.ContactName,
        EmailAddress = result.EmailAddress,
        DisplayName = result.DisplayName,
        Alerts = (result.AlertSettings ?? new AlertSettingsDto()).ToFollowAlertsDto()
    };

    /// <summary>
    /// Standardalarmerne fra Dexcoms egen app med de felter, kaldet har sat. Grænserne omregnes fra mmol/L til mg/dL:
    /// høj er MinValue (over), lav er MaxValue (under). Akut lav og ingen data har ingen grænse, der kan sættes.
    /// </summary>
    public static AlertSettingsDto ToAlertSettingsDto(this FollowAlertsDto? alerts)
    {
        var settings = new AlertSettingsDto();
        if (alerts is null)
        {
            return settings;
        }

        alerts.High.ApplyTo(settings.HighAlert);
        if (alerts.High?.Threshold is { } high)
        {
            settings.HighAlert.MinValue = GlucoseUnitHelper.ToMgdl(high);
        }

        alerts.Low.ApplyTo(settings.LowAlert);
        if (alerts.Low?.Threshold is { } low)
        {
            settings.LowAlert.MaxValue = GlucoseUnitHelper.ToMgdl(low);
        }

        alerts.UrgentLow.ApplyTo(settings.FixedLowAlert);
        alerts.NoData.ApplyTo(settings.NoDataAlert);
        return settings;
    }

    private static void ApplyTo(this FollowAlertDto? source, AlertDto target)
    {
        if (source is null)
        {
            return;
        }

        if (source.IsEnabled is { } isEnabled)
        {
            target.IsEnabled = isEnabled;
        }

        if (source.DelayMinutes is { } delay)
        {
            target.AlarmDelay = TimeSpan.FromMinutes(delay);
        }

        if (source.RepeatMinutes is { } repeat)
        {
            target.RealarmDelay = TimeSpan.FromMinutes(repeat);
        }
    }

    private static FollowAlertsDto ToFollowAlertsDto(this AlertSettingsDto settings) => new()
    {
        High = settings.HighAlert.ToFollowAlertDto(GlucoseUnitHelper.ToMmol(settings.HighAlert.MinValue)),
        Low = settings.LowAlert.ToFollowAlertDto(GlucoseUnitHelper.ToMmol(settings.LowAlert.MaxValue)),
        UrgentLow = settings.FixedLowAlert.ToFollowAlertDto(GlucoseUnitHelper.ToMmol(settings.FixedLowAlert.MaxValue)),
        NoData = settings.NoDataAlert.ToFollowAlertDto(threshold: null)
    };

    private static FollowAlertDto ToFollowAlertDto(this AlertDto alert, decimal? threshold) => new()
    {
        IsEnabled = alert.IsEnabled,
        Threshold = threshold,
        DelayMinutes = (int)alert.AlarmDelay.TotalMinutes,
        RepeatMinutes = (int)alert.RealarmDelay.TotalMinutes
    };
}
