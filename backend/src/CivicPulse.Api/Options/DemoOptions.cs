namespace CivicPulse.Api.Options;

public sealed class DemoOptions
{
    public const string SectionName = "Demo";

    public bool Enabled { get; set; }

    public override string ToString() => $"{nameof(DemoOptions)} {{ Enabled = {Enabled} }}";
}
