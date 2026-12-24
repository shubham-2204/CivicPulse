namespace CivicPulse.Application.Validation;

/// <summary>Officer create field rules (TRD §9.12 API-43).</summary>
public static class CreateOfficerValidator
{
    public const string PasswordRuleCode = RegisterCitizenValidator.PasswordRuleCode;
    public const string EmailAlreadyRegistered = RegisterCitizenValidator.EmailAlreadyRegistered;

    public static IReadOnlyDictionary<string, string[]> Validate(
        string? displayName,
        string? email,
        string? password)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors["displayName"] = ["REQUIRED"];
        }
        else if (name.Length < 2)
        {
            errors["displayName"] = ["TOO_SHORT"];
        }
        else if (name.Length > 80)
        {
            errors["displayName"] = ["TOO_LONG"];
        }

        var normalizedEmail = email?.Trim() ?? string.Empty;
        if (normalizedEmail.Length == 0 || normalizedEmail.Length > 190 || !EmailFormat.IsValid(normalizedEmail))
        {
            errors["email"] = ["INVALID_EMAIL"];
        }

        if (!PasswordRule.IsValid(password))
        {
            errors["password"] = [PasswordRuleCode];
        }

        return errors;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
