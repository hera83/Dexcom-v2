using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using api.Services.Dexcom.Dtos.Publisher;

namespace api.Services.Dexcom;

/// <summary>
/// Læser Dexcoms trend, som kommer som navn (<c>"Flat"</c>, <c>"SingleDown"</c>) eller i det ældre format som tal (0-9).
/// Store og små bogstaver er ligegyldige, og en ukendt værdi bliver <see cref="GlucoseTrend.Unknown"/>, så en ny trend ikke vælter hele svaret.
/// </summary>
public sealed class GlucoseTrendJsonConverter : JsonConverter<GlucoseTrend>
{
    private static readonly Dictionary<string, GlucoseTrend> TrendsByName =
        Enum.GetValues<GlucoseTrend>().ToDictionary(trend => trend.ToString(), StringComparer.OrdinalIgnoreCase);

    public override GlucoseTrend Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Number => reader.TryGetInt32(out var number) ? FromNumber(number) : GlucoseTrend.Unknown,
            JsonTokenType.String => FromText(reader.GetString()),
            JsonTokenType.Null => GlucoseTrend.Unknown,
            _ => throw new JsonException($"Forventede en trend som tekst eller tal, men fik {reader.TokenType}.")
        };

    // Dexcoms upload-endpoints bruger det ældre talformat.
    public override void Write(Utf8JsonWriter writer, GlucoseTrend value, JsonSerializerOptions options) =>
        writer.WriteNumberValue((int)value);

    private static GlucoseTrend FromNumber(int number) =>
        number is >= (int)GlucoseTrend.None and <= (int)GlucoseTrend.RateOutOfRange ? (GlucoseTrend)number : GlucoseTrend.Unknown;

    private static GlucoseTrend FromText(string? text)
    {
        var value = text?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return GlucoseTrend.Unknown;
        }

        if (int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number))
        {
            return FromNumber(number);
        }

        return TrendsByName.GetValueOrDefault(value, GlucoseTrend.Unknown);
    }
}
