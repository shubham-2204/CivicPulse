using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;

namespace CivicPulse.UnitTests.Domain;

public sealed class PriorityCalculatorTests
{
    [Theory]
    [InlineData(1, ComplaintStatus.Reported, Priority.Low)]
    [InlineData(2, ComplaintStatus.Reported, Priority.Medium)]
    [InlineData(4, ComplaintStatus.Assigned, Priority.Medium)]
    [InlineData(5, ComplaintStatus.InProgress, Priority.High)]
    [InlineData(9, ComplaintStatus.Resolved, Priority.High)]
    [Trait("Req", "BR-PRI-02")]
    public void For_ReporterCountBands(int reporters, ComplaintStatus status, Priority expected)
    {
        Assert.Equal(expected, PriorityCalculator.For(reporters, status));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(100)]
    [Trait("Req", "BR-PRI-02")]
    public void For_Closed_IsAlwaysLow(int reporters)
    {
        Assert.Equal(Priority.Low, PriorityCalculator.For(reporters, ComplaintStatus.Closed));
    }

    [Fact]
    [Trait("Req", "BR-PRI-02")]
    public void For_Rejected_UsesReporterCount()
    {
        Assert.Equal(Priority.High, PriorityCalculator.For(5, ComplaintStatus.Rejected));
        Assert.Equal(Priority.Low, PriorityCalculator.For(1, ComplaintStatus.Rejected));
    }
}
