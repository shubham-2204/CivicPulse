namespace CivicPulse.Domain.Entities;

/// <summary>Account row (DATABASE_SCHEMA §8.3). Private setters; behaviour methods arrive later.</summary>
public sealed class User
{
    private User()
    {
    }

    public long Id { get; private set; }

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public string DisplayName { get; private set; } = null!;

    public UserRole Role { get; private set; }

    public bool Enabled { get; private set; }

    public long? DepartmentId { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    public string? Phone { get; private set; }

    public string? Address { get; private set; }

    public string? City { get; private set; }

    public string? PostalCode { get; private set; }

    public string? Neighbourhood { get; private set; }

    public double? HomeLatitude { get; private set; }

    public double? HomeLongitude { get; private set; }

    public Language Language { get; private set; }

    public ThemePreference Theme { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static User CreateCitizen(
        string email,
        string passwordHash,
        string displayName,
        DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        var now = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
        return new User
        {
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            DisplayName = displayName.Trim(),
            Role = UserRole.Citizen,
            Enabled = true,
            Language = Language.English,
            Theme = ThemePreference.System,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public static User CreateAdministrator(
        string email,
        string passwordHash,
        string displayName,
        DateTime createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        var name = string.IsNullOrWhiteSpace(displayName) ? "Administrator" : displayName.Trim();
        var now = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
        return new User
        {
            Email = email.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            DisplayName = name,
            Role = UserRole.Administrator,
            Enabled = true,
            Language = Language.English,
            Theme = ThemePreference.System,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Disabled system citizen for anonymous reports (TRD §12.5, TD-39).</summary>
    public static User CreateAnonymous(DateTime createdAtUtc)
    {
        var now = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
        return new User
        {
            Email = AnonymousAccount.Email,
            PasswordHash = AnonymousAccount.UnusablePasswordHash,
            DisplayName = AnonymousAccount.DisplayName,
            Role = UserRole.Citizen,
            Enabled = false,
            Language = Language.English,
            Theme = ThemePreference.System,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void SetPreferences(Language? language, ThemePreference? theme, DateTime updatedAtUtc)
    {
        if (language is null && theme is null)
        {
            return;
        }

        if (language is not null)
        {
            Language = language.Value;
        }

        if (theme is not null)
        {
            Theme = theme.Value;
        }

        UpdatedAt = DateTime.SpecifyKind(updatedAtUtc, DateTimeKind.Utc);
    }
}
