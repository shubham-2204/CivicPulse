namespace CivicPulse.UnitTests.Architecture;

public sealed class ExclusionInspectionTests
{
    [Fact]
    [Trait("Req", "IMP-163")]
    [Trait("Req", "EX-01")]
    [Trait("Req", "EX-02")]
    public void Production_source_has_no_notification_or_escalation_implementation()
    {
        var forbidden = new[]
        {
            "SmtpClient",
            "SendEmail",
            "IEmailSender",
            "EscalateComplaint",
            "AutoClose",
            "NotifyOverdue",
        };

        var hits = SourceFiles.InAllProductionProjects()
            .SelectMany(file => forbidden
                .Where(token => file.Code.Contains(token, StringComparison.Ordinal))
                .Select(token => $"{file.RelativePath}:{token}"))
            .ToList();

        Assert.Empty(hits);
    }
}
