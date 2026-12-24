using System.Text;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Application.Validation;

/// <summary>
/// Password length rule: 10–72 characters and at most 72 UTF-8 bytes (BR-AUTH-02, TD-15).
/// </summary>
public static class PasswordRule
{
    public const int MinLength = 10;
    public const int MaxLength = 72;
    public const int MaxUtf8Bytes = 72;

    public const string FailureMessage =
        "Use at least 10 characters and no more than 72 UTF-8 bytes for your password.";

    public static bool IsValid(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        if (password.Length < MinLength
            || password.Length > MaxLength)
        {
            return false;
        }

        var utf8Bytes = Encoding.UTF8.GetByteCount(password);
        return utf8Bytes <= MaxUtf8Bytes;
    }

    public static void EnsureValid(string? password)
    {
        if (IsValid(password))
        {
            return;
        }

        throw new ValidationException(
            ErrorCodes.ValidationFailed,
            new Dictionary<string, string[]>
            {
                ["password"] = [FailureMessage],
            });
    }
}
