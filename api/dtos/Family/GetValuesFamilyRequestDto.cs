using System.ComponentModel.DataAnnotations;
using api.Extensions;

namespace api.Dtos.Family;

public class GetValuesFamilyRequestDto : IValidatableObject
{
    public static readonly TimeSpan DefaultPeriod = TimeSpan.FromHours(24);
    public static readonly TimeSpan MaxPeriod = TimeSpan.FromDays(31);

    /// <summary>Fra og med dette tidspunkt (UTC). Standard: 24 timer før ToUtc.</summary>
    public DateTime? FromUtc { get; set; }

    /// <summary>Til, men ikke med, dette tidspunkt (UTC). Standard: nu.</summary>
    public DateTime? ToUtc { get; set; }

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
    }
}
