using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using api.Extensions;

namespace api.Dtos.Family;

[Description("Periode og interval til statistikken. Alle felter er valgfrie: standard er de seneste 14 dage og 3.9-10.0 mmol/L, og perioden må højst være 90 dage.")]
public class GetStatisticsFamilyRequestDto : IValidatableObject
{
    public static readonly TimeSpan DefaultPeriod = TimeSpan.FromDays(14);
    public static readonly TimeSpan MaxPeriod = TimeSpan.FromDays(90);

    [Description("Fra og med dette tidspunkt (UTC, ISO 8601). Standard: 14 dage før ToUtc.")]
    public DateTime? FromUtc { get; set; }

    [Description("Til, men ikke med, dette tidspunkt (UTC, ISO 8601). Standard: nu.")]
    public DateTime? ToUtc { get; set; }

    [Description("Intervallets nedre grænse i mmol/L (fra og med), 2.0-25.0. Standard 3.9. Skal være mindre end High.")]
    [Range(2.0, 25.0)]
    public double Low { get; set; } = 3.9;

    [Description("Intervallets øvre grænse i mmol/L (til og med), 2.0-25.0. Standard 10.0.")]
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
