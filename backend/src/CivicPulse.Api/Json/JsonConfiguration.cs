using System.Text.Json;
using System.Text.Json.Serialization;

namespace CivicPulse.Api.Json;

/// <summary>System.Text.Json conventions for API request and response bodies.</summary>
public static class JsonConfiguration
{
    public static void Apply(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        options.Converters.Add(new JsonStringEnumConverter(new UpperSnakeCaseNamingPolicy()));
        options.Converters.Add(new UtcDateTimeJsonConverter());
    }
}
