using System.ComponentModel.DataAnnotations;
using api.Extensions;

namespace api.Dtos.Family;

public class GetStatisticsFamilyRequestDto : IValidatableObject
{
    public static readonly TimeSpan DefaultPeriod = TimeSpan.FromDays(14);
    public static readonly TimeSpan MaxPeriod = TimeSpan.FromDays(90);

    /// <summary>Fra og med dette tidspunkt (UTC). Standard: 14 dage før ToUtc.</summary>
    public DateTime? FromUtc { get; set; }

    /// <summary>Til, men ikke med, dette tidspunkt (UTC). Standard: nu.</summary>
    public DateTime? ToUtc { get; set; }

    /// <summary>Intervallets nedre grænse i mmol/L (fra og med). Standard 3.9.</summary>
    [Range(2.0, 25.0)]
    public double Low { get; set; } = 3.9;

    /// <summary>Intervallets øvre grænse i mmol/L (til og med). Standard 10.0.</summary>
    [Range(2.0, 25.0)]
    public double High { get; set; } = 10.0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var (from, to) = (FromUtc, ToUtc).ToPeriod(DefaultPeriod, DateTime.UtcNow);
        if (from >= to)
        {
            yield return new ValidationResult("FromUtc skal være før ToUtc.", [nameof(FromUtc), nameof(ToUtc)]);
        }
        else if (to - from > MaxPeriod)
        {
            yield return new ValidationResult($"Perioden må højst være {MaxPeriod.TotalDays:0} dage.", [nameof(FromUtc), nameof(ToUtc)]);
        }

        if (Low >= High)
        {
            yield return new ValidationResult("Low skal være mindre end High.", [nameof(Low), nameof(High)]);
        }
    }
}
