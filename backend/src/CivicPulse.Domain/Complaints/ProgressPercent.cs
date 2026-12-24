using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Complaints;

/// <summary>Stage progress for community cards (BR-COM-08). Not a time estimate.</summary>
public static class ProgressPercent
{
    public static int For(ComplaintStatus status) => status switch
    {
        ComplaintStatus.Reported => 0,
        ComplaintStatus.Assigned => 25,
        ComplaintStatus.InProgress => 50,
        ComplaintStatus.Resolved => 85,
        ComplaintStatus.Closed => 100,
        ComplaintStatus.Rejected => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
