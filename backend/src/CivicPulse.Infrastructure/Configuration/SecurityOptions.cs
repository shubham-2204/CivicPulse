using System.ComponentModel.DataAnnotations;

namespace CivicPulse.Infrastructure.Configuration;

/// <summary>Security settings (TRD 24.2). Secret values never appear in ToString.</summary>
public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public string SessionSigningKey { get; set; } = string.Empty;

    public string FingerprintKey { get; set; } = string.Empty;

    [Range(1, 480)]
    public int SessionMinutes { get; set; } = 30;

    public bool CookieSecure { get; set; } = true;

    public override string ToString() => nameof(SecurityOptions);
}
