using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Enums;

namespace CivicPulse.UnitTests.Domain;

public sealed class ProgressPercentTests
{
    [Theory]
    [InlineData(ComplaintStatus.Reported, 0)]
    [InlineData(ComplaintStatus.Assigned, 25)]
    [InlineData(ComplaintStatus.InProgress, 50)]
    [InlineData(ComplaintStatus.Resolved, 85)]
    [InlineData(ComplaintStatus.Closed, 100)]
    [InlineData(ComplaintStatus.Rejected, 0)]
    [Trait("Req", "BR-COM-08")]
    public void For_EachStatus(ComplaintStatus status, int expected)
    {
        Assert.Equal(expected, ProgressPercent.For(status));
    }
}
