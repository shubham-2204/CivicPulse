namespace CivicPulse.Infrastructure.Configuration;

/// <summary>Bootstrap administrator settings (TRD 24.2). Password never appears in ToString.</summary>
public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public override string ToString() => nameof(AdminOptions);
}
