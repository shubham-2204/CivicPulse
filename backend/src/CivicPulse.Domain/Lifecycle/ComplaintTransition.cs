using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;

namespace CivicPulse.Domain.Lifecycle;

/// <summary>One allowed row of the complaint transition table.</summary>
public sealed class ComplaintTransition
{
    public ComplaintTransition(
        ComplaintAction action,
        ComplaintStatus fromStatus,
        ComplaintStatus toStatus,
        ComplaintEventCode eventCode,
        bool touchUpdatedAt,
        ErrorCode conflictCode)
    {
        Action = action;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        EventCode = eventCode;
        TouchUpdatedAt = touchUpdatedAt;
        ConflictCode = conflictCode;
    }

    public ComplaintAction Action { get; }

    public ComplaintStatus FromStatus { get; }

    public ComplaintStatus ToStatus { get; }

    public ComplaintEventCode EventCode { get; }

    public bool TouchUpdatedAt { get; }

    public ErrorCode ConflictCode { get; }
}
