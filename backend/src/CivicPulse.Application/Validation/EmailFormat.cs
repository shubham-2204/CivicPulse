using System.Net.Mail;
using System.Text;

namespace CivicPulse.Application.Validation;

/// <summary>Mailbox format used by citizen registration and officer creation.</summary>
public static class EmailFormat
{
    public static bool IsValid(string email)
    {
        ArgumentNullException.ThrowIfNull(email);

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
