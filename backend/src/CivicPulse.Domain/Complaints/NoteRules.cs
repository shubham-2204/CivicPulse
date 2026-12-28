namespace CivicPulse.Domain.Complaints;

/// <summary>
/// Note validation. Trimmed length ≥ 5; submitted length ≤ 1,000;
/// lengths are UTF-16 code units (<see cref="string.Length"/> in .NET).
/// </summary>
public static class NoteRules
{
    public static bool TryNormalize(string? submitted, out string trimmed)
    {
        if (submitted is null)
        {
            trimmed = string.Empty;
            return false;
        }

        // Submitted upper bound is on the raw text, before trimming.
        if (submitted.Length > DomainLimits.NoteMaxLength)
        {
            trimmed = string.Empty;
            return false;
        }

        trimmed = submitted.Trim();
        if (trimmed.Length < DomainLimits.NoteMinLength)
        {
            trimmed = string.Empty;
            return false;
        }

        return true;
    }
}
