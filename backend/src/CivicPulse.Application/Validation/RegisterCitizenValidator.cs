using System.Net.Mail;
using System.Text;

namespace CivicPulse.Application.Validation;

/// <summary>Registration field rules in PRD order (TRD §9.3 API-03).</summary>
public static class RegisterCitizenValidator
{
    public const string PasswordsDoNotMatch = "PASSWORDS_DO_NOT_MATCH";
    public const string PasswordRuleCode = "PASSWORD_RULE";
    public const string EmailAlreadyRegistered = "EMAIL_ALREADY_REGISTERED";

    public static IReadOnlyDictionary<string, string[]> Validate(
        string? displayName,
        string? email,
        string? password,
        string? passwordConfirmation)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            errors["displayName"] = ["REQUIRED"];
        }
        else if (name.Length > 80)
        {
            errors["displayName"] = ["TOO_LONG"];
        }

        var normalizedEmail = email?.Trim() ?? string.Empty;
        if (normalizedEmail.Length == 0 || normalizedEmail.Length > 190 || !IsValidEmail(normalizedEmail))
        {
            errors["email"] = ["INVALID_EMAIL"];
        }

        if (!PasswordRule.IsValid(password))
        {
            errors["password"] = [PasswordRuleCode];
        }

        if (!string.Equals(password, passwordConfirmation, StringComparison.Ordinal))
        {
            errors["passwordConfirmation"] = [PasswordsDoNotMatch];
        }

        return errors;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static bool IsValidEmail(string email)
    {
        try
        {
            var parsed = new MailAddress(email);
            return string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase)
                && Encoding.UTF8.GetByteCount(email) <= 190;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
