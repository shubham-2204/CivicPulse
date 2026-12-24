namespace CivicPulse.Domain.Complaints;

/// <summary>
/// Complaint reference format and public-tracking parser (BR-RPT-03, BR-PUB-01).
/// Generated form: CP-&lt;UTC year&gt;-&lt;12 upper-case hex&gt;.
/// Lookup: trim, 1–40 of [A-Za-z0-9-], case-insensitive → upper-case.
/// </summary>
public static class ReferenceNumber
{
    private const int HexByteCount = 6;
    private const int LookupMinLength = 1;
    private const int LookupMaxLength = 40;

    public static string Create(int utcYear, IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(random);

        Span<byte> bytes = stackalloc byte[HexByteCount];
        random.Fill(bytes);
        return $"CP-{utcYear:D4}-{Convert.ToHexString(bytes)}";
    }

    public static bool TryNormalizeForLookup(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (input is null)
        {
            return false;
        }

        var trimmed = input.Trim();
        if (trimmed.Length is < LookupMinLength or > LookupMaxLength)
        {
            return false;
        }

        foreach (var ch in trimmed)
        {
            if (!IsLookupCharacter(ch))
            {
                return false;
            }
        }

        normalized = trimmed.ToUpperInvariant();
        return true;
    }

    private static bool IsLookupCharacter(char ch) =>
        (ch >= 'A' && ch <= 'Z')
        || (ch >= 'a' && ch <= 'z')
        || (ch >= '0' && ch <= '9')
        || ch == '-';
}
