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
}
