using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Security;

/// <summary>Authenticated caller resolved from the session handler (TRD §6.6).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    long Id { get; }

    UserRole Role { get; }

    string DisplayName { get; }

    Guid SessionId { get; }

    Language Language { get; }

    ThemePreference Theme { get; }
}
