using System.Text.Json;
using System.Text.Json.Serialization;

namespace CivicPulse.Api.Json;

/// <summary>ISO-8601 UTC with a trailing Z.</summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetDateTime();
        return value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = DateTime.SpecifyKind(
            value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime(),
            DateTimeKind.Utc);
        writer.WriteStringValue(utc.ToString("o"));
    }
}
