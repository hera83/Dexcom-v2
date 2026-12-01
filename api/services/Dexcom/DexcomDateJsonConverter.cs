using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace api.Services.Dexcom;

/// <summary>
/// Læser Dexcoms datoer: <c>Date(1762866000000)</c>, <c>Date(1762866000000+0100)</c> og det ældre <c>/Date(1762866000000)/</c>.
/// Tallet er millisekunder siden 1970 i UTC. En tidszone som <c>+0100</c> bliver resultatets offset og flytter ikke tidspunktet.
/// De ældre endpoints (fx følgerlisten) sender objektet <c>{ "DateTime": "/Date(…)/", "OffsetMinutes": 60 }</c>, hvor
/// OffsetMinutes på samme måde kun bliver offset.
/// </summary>
public sealed partial class DexcomDateJsonConverter : JsonConverter<DateTimeOffset>
{
    private static readonly TimeSpan MaxOffset = TimeSpan.FromHours(14);

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.StartObject)
        {
            return ReadObject(ref reader);
        }

        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Forventede en Dexcom-dato som tekst eller objekt, men fik {reader.TokenType}.");
        }

        var text = reader.GetString() ?? string.Empty;
        return TryParse(text, out var value) ? value : throw new JsonException($"Ukendt datoformat fra Dexcom: '{text}'.");
    }

    private static DateTimeOffset ReadObject(ref Utf8JsonReader reader)
    {
        DateTimeOffset? instant = null;
        var offsetMinutes = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            if (string.Equals(name, "DateTime", StringComparison.OrdinalIgnoreCase))
            {
                var text = reader.TokenType == JsonTokenType.String ? reader.GetString() ?? string.Empty : string.Empty;
                instant = TryParse(text, out var parsed) ? parsed : throw new JsonException($"Ukendt datoformat fra Dexcom i DateTime: '{text}'.");
            }
            else if (string.Equals(name, "OffsetMinutes", StringComparison.OrdinalIgnoreCase))
            {
                if (reader.TokenType != JsonTokenType.Number || !reader.TryGetInt32(out offsetMinutes))
                {
                    throw new JsonException("OffsetMinutes i en Dexcom-dato er ikke et heltal.");
                }
            }
            else
            {
                reader.Skip();
            }
        }

        if (instant is null)
        {
            throw new JsonException("En Dexcom-dato mangler feltet DateTime.");
        }

        var offset = TimeSpan.FromMinutes(offsetMinutes);
        if (offset.Duration() > MaxOffset)
        {
            throw new JsonException($"OffsetMinutes i en Dexcom-dato er uden for ±14 timer ({offsetMinutes}).");
        }

        try
        {
            return instant.Value.ToOffset(offset);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new JsonException("En Dexcom-dato ligger uden for det, DateTimeOffset kan rumme.");
        }
    }

    // Det ældre format, som Dexcoms upload-endpoints bruger.
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue($"/Date({value.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)})/");

    private static bool TryParse(string text, out DateTimeOffset value)
    {
        value = default;
        var match = DatePattern().Match(text);
        if (!match.Success ||
            !long.TryParse(match.Groups["ms"].ValueSpan, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var milliseconds))
        {
            return false;
        }

        try
        {
            var instant = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
            if (!match.Groups["offset"].Success)
            {
                value = instant;
                return true;
            }

            var offsetText = match.Groups["offset"].ValueSpan;
            var hours = int.Parse(offsetText[1..3], NumberStyles.None, CultureInfo.InvariantCulture);
            var minutes = int.Parse(offsetText[3..5], NumberStyles.None, CultureInfo.InvariantCulture);
            var offset = new TimeSpan(hours, minutes, 0);
            if (minutes >= 60 || offset > MaxOffset)
            {
                return false;
            }

            value = instant.ToOffset(offsetText[0] == '-' ? -offset : offset);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            // Tidspunktet eller offset'et ligger uden for det, DateTimeOffset kan rumme.
            return false;
        }
    }

    [GeneratedRegex(@"^/?Date\((?<ms>-?\d{1,15})(?<offset>[+-]\d{4})?\)/?$", RegexOptions.CultureInvariant)]
    private static partial Regex DatePattern();
}
