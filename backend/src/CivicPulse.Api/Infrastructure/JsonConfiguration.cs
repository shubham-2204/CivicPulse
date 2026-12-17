using System.Text.Json;
using System.Text.Json.Serialization;

namespace CivicPulse.Api.Infrastructure;

/// <summary>System.Text.Json conventions of TRD 6.6 / 8.2.</summary>
public static class JsonConfiguration
{
    public static void Apply(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        options.Converters.Add(new JsonStringEnumConverter(new UpperSnakeCaseNamingPolicy()));
        options.Converters.Add(new UtcDateTimeConverter());
    }
}

/// <summary>Writes enum names as UPPER_SNAKE_CASE (e.g. InProgress → IN_PROGRESS).</summary>
public sealed class UpperSnakeCaseNamingPolicy : JsonNamingPolicy
{
    public override string ConvertName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        Span<char> buffer = stackalloc char[(name.Length * 2) + 1];
        var written = 0;
        for (var i = 0; i < name.Length; i++)
        {
            var ch = name[i];
            if (i > 0 && char.IsUpper(ch))
            {
                buffer[written++] = '_';
            }

            buffer[written++] = char.ToUpperInvariant(ch);
        }

        return new string(buffer[..written]);
    }
}

/// <summary>ISO-8601 UTC with a trailing Z.</summary>
public sealed class UtcDateTimeConverter : JsonConverter<DateTime>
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
