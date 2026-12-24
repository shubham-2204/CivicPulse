using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;

namespace CivicPulse.UnitTests.Domain;

public sealed class SlaCalculatorTests
{
    private static readonly DateTime _created = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    [Trait("Req", "BR-SLA-02")]
    public void DueAt_AddsTargetHours()
    {
        Assert.Equal(_created.AddHours(48), SlaCalculator.DueAt(_created, 48));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [Trait("Req", "BR-SLA-02")]
    public void DueAt_ZeroOrNegativeTarget_BecomesOneHour(int targetHours)
    {
        Assert.Equal(_created.AddHours(1), SlaCalculator.DueAt(_created, targetHours));
    }

    [Theory]
    [InlineData(ComplaintStatus.Reported)]
    [InlineData(ComplaintStatus.Assigned)]
    [InlineData(ComplaintStatus.InProgress)]
    [Trait("Req", "BR-SLA-03")]
    public void IsOverdue_OpenStatuses_BeforeAtAfter(ComplaintStatus status)
    {
        var due = _created.AddHours(24);
        Assert.False(SlaCalculator.IsOverdue(status, due, due.AddSeconds(-1)));
        Assert.False(SlaCalculator.IsOverdue(status, due, due));
        Assert.True(SlaCalculator.IsOverdue(status, due, due.AddSeconds(1)));
    }

    [Theory]
    [InlineData(ComplaintStatus.Resolved)]
    [InlineData(ComplaintStatus.Closed)]
    [InlineData(ComplaintStatus.Rejected)]
    [Trait("Req", "BR-SLA-03")]
    public void IsOverdue_TerminalStatuses_Never(ComplaintStatus status)
    {
        var due = _created.AddHours(24);
        Assert.False(SlaCalculator.IsOverdue(status, due, due.AddDays(10)));
    }
}
