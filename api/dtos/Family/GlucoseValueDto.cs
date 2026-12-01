using System.ComponentModel;

namespace api.Dtos.Family;

[Description("Én glukoseværdi i mmol/L. Sensoren måler én gang pr. 5 minutter.")]
public class GlucoseValueDto
{
    [Description("Målingens tidspunkt (UTC).")]
    public DateTime TimestampUtc { get; set; }

    [Description("Værdien i mmol/L med én decimal.")]
    public decimal Value { get; set; }

    [Description("Dexcoms trendpil: DoubleUp (stiger hurtigt), SingleUp, FortyFiveUp, Flat (stabil), FortyFiveDown, SingleDown, DoubleDown (falder hurtigt), NotComputable, RateOutOfRange, None eller Unknown.")]
    public string Trend { get; set; } = string.Empty;
}
