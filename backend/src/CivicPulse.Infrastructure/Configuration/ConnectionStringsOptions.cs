namespace CivicPulse.Infrastructure.Configuration;

/// <summary>Database connection settings (TRD 24.2). Password never appears in ToString.</summary>
public sealed class ConnectionStringsOptions
{
    public const string SectionName = "ConnectionStrings";

    public string Default { get; set; } = string.Empty;

    public string Migration { get; set; } = string.Empty;

    public override string ToString() => nameof(ConnectionStringsOptions);
}
