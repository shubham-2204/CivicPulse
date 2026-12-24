namespace CivicPulse.Application.Insights;

/// <summary>
/// CSV cell formula protection and quoting (TRD 17.6, BR-INS-06, TD-26).
/// Apply <see cref="Safe"/> before <see cref="Quote"/>.
/// </summary>
public static class CsvCell
{
    public static string Safe(string? value)
    {
        var text = value ?? string.Empty;

        if (text.Length > 0 && IsControlPrefix(text[0]))
        {
            return "'" + text;
        }

        var withoutLeadingSpaces = text.TrimStart(' ');
        if (withoutLeadingSpaces.Length > 0 && IsFormulaPrefix(withoutLeadingSpaces[0]))
        {
            return "'" + text;
        }

        return text;
    }

    public static string Quote(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    public static string Format(string? value) => Quote(Safe(value));

    private static bool IsFormulaPrefix(char ch) =>
        ch is '=' or '+' or '-' or '@';

    private static bool IsControlPrefix(char ch) =>
        ch is '\t' or '\r' or '\n';
}
