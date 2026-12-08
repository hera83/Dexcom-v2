namespace api.Extensions;

public static class DateTimeExtensions
{
    /// <summary>
    /// Tidspunktet i UTC. Et tidspunkt uden tidszone (Kind Unspecified) regnes som UTC, fordi parametrene hedder …Utc.
    /// </summary>
    public static DateTime ToUtc(this DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>
    /// En periode ud fra valgfrie grænser: uden ToUtc slutter perioden nu, og uden FromUtc er den defaultLength lang.
    /// </summary>
    public static (DateTime FromUtc, DateTime ToUtc) ToPeriod(this (DateTime? FromUtc, DateTime? ToUtc) period, TimeSpan defaultLength, DateTime nowUtc)
    {
        var to = period.ToUtc?.ToUtc() ?? nowUtc;
        var from = period.FromUtc?.ToUtc() ?? to - defaultLength;
        return (from, to);
    }
}
