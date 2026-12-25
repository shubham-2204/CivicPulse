using System.Text.Json;

namespace CivicPulse.Api.Json;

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
