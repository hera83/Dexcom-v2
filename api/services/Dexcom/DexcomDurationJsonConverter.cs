using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml;

namespace api.Services.Dexcom;

/// <summary>
/// Varigheder i Dexcoms format: ISO 8601 som i Dexcoms egen app ("PT30M", "PT1H", "PT0M").
/// Hele timer skrives som timer og ellers hele minutter. Andet skrives, som XmlConvert gør det (fx "PT1M30S").
/// Læsning tager alle ISO 8601-varigheder, som XmlConvert forstår.
/// </summary>
public sealed class DexcomDurationJsonConverter : JsonConverter<TimeSpan>
{
    public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Forventede en varighed som tekst (fx \"PT30M\"), men fik {reader.TokenType}.");
        }

        try
        {
            return XmlConvert.ToTimeSpan(reader.GetString() ?? string.Empty);
        }
        catch (FormatException)
        {
            throw new JsonException("Varigheden er ikke i ISO 8601-format (fx \"PT30M\").");
        }
        catch (OverflowException)
        {
            throw new JsonException("Varigheden er for lang.");
        }
    }

    public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options) =>
        writer.WriteStringValue(Format(value));

    public static string Format(TimeSpan value)
    {
        if (value < TimeSpan.Zero || value.Ticks % TimeSpan.TicksPerMinute != 0)
        {
            return XmlConvert.ToString(value);
        }

        return value > TimeSpan.Zero && value.Ticks % TimeSpan.TicksPerHour == 0
            ? $"PT{value.Ticks / TimeSpan.TicksPerHour}H"
            : $"PT{value.Ticks / TimeSpan.TicksPerMinute}M";
    }
}
