using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Domain.Lifecycle;

/// <summary>
/// Single source for allowed status transitions (TRD §14.4; PRD §8.3–§8.4).
/// Controllers and use cases never compare statuses themselves.
/// </summary>
public static class ComplaintStateMachine
{
    private static readonly ComplaintTransition[] _transitions =
    [
        new(
            ComplaintAction.Assign,
            ComplaintStatus.Reported,
            ComplaintStatus.Assigned,
            ComplaintEventCode.Assigned,
            touchUpdatedAt: true,
            ErrorCodes.AssignStatusConflict),
        new(
            ComplaintAction.Reassign,
            ComplaintStatus.Assigned,
            ComplaintStatus.Assigned,
            ComplaintEventCode.Reassigned,
            touchUpdatedAt: true,
            ErrorCodes.AssignStatusConflict),
        new(
            ComplaintAction.Reject,
            ComplaintStatus.Reported,
            ComplaintStatus.Rejected,
            ComplaintEventCode.Rejected,
            touchUpdatedAt: true,
            ErrorCodes.RejectStatusConflict),
        new(
            ComplaintAction.StartWork,
            ComplaintStatus.Assigned,
            ComplaintStatus.InProgress,
            ComplaintEventCode.WorkStarted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.PostProgress,
            ComplaintStatus.InProgress,
            ComplaintStatus.InProgress,
            ComplaintEventCode.ProgressUpdate,
            touchUpdatedAt: false,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Resolve,
            ComplaintStatus.InProgress,
            ComplaintStatus.Resolved,
            ComplaintEventCode.RepairSubmitted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Confirm,
            ComplaintStatus.Resolved,
            ComplaintStatus.Closed,
            ComplaintEventCode.CitizenConfirmed,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Reopen,
            ComplaintStatus.Resolved,
            ComplaintStatus.InProgress,
            ComplaintEventCode.Reopened,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.SoftDelete,
            ComplaintStatus.Reported,
            ComplaintStatus.Reported,
            ComplaintEventCode.Deleted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.SoftDelete,
            ComplaintStatus.Assigned,
            ComplaintStatus.Assigned,
            ComplaintEventCode.Deleted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.SoftDelete,
            ComplaintStatus.InProgress,
            ComplaintStatus.InProgress,
            ComplaintEventCode.Deleted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.SoftDelete,
            ComplaintStatus.Resolved,
            ComplaintStatus.Resolved,
            ComplaintEventCode.Deleted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.SoftDelete,
            ComplaintStatus.Closed,
            ComplaintStatus.Closed,
            ComplaintEventCode.Deleted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.SoftDelete,
            ComplaintStatus.Rejected,
            ComplaintStatus.Rejected,
            ComplaintEventCode.Deleted,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Restore,
            ComplaintStatus.Reported,
            ComplaintStatus.Reported,
            ComplaintEventCode.Restored,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Restore,
            ComplaintStatus.Assigned,
            ComplaintStatus.Assigned,
            ComplaintEventCode.Restored,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Restore,
            ComplaintStatus.InProgress,
            ComplaintStatus.InProgress,
            ComplaintEventCode.Restored,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Restore,
            ComplaintStatus.Resolved,
            ComplaintStatus.Resolved,
            ComplaintEventCode.Restored,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Restore,
            ComplaintStatus.Closed,
            ComplaintStatus.Closed,
            ComplaintEventCode.Restored,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
        new(
            ComplaintAction.Restore,
            ComplaintStatus.Rejected,
            ComplaintStatus.Rejected,
            ComplaintEventCode.Restored,
            touchUpdatedAt: true,
            ErrorCodes.StatusConflict),
    ];

    public static IReadOnlyList<ComplaintTransition> All => _transitions;

    /// <summary>PRD §8.4 Available(actions) projection for the UI actions array.</summary>
    public static IReadOnlyList<ComplaintAction> Available(
        ComplaintActorKind actor,
        ComplaintStatus status,
        bool isDeleted)
    {
        if (isDeleted)
        {
            return actor == ComplaintActorKind.Owner
                ? [ComplaintAction.Restore]
                : Array.Empty<ComplaintAction>();
        }

        return actor switch
        {
            ComplaintActorKind.Administrator => status switch
            {
                ComplaintStatus.Reported => [ComplaintAction.Assign, ComplaintAction.Reject],
                ComplaintStatus.Assigned => [ComplaintAction.Reassign],
                _ => Array.Empty<ComplaintAction>(),
            },
            ComplaintActorKind.AssignedOfficer => status switch
            {
                ComplaintStatus.Assigned => [ComplaintAction.StartWork],
                ComplaintStatus.InProgress => [ComplaintAction.PostProgress, ComplaintAction.Resolve],
                _ => Array.Empty<ComplaintAction>(),
            },
            ComplaintActorKind.Owner => status switch
            {
                ComplaintStatus.Resolved =>
                [
                    ComplaintAction.Confirm,
                    ComplaintAction.Reopen,
                    ComplaintAction.SoftDelete,
                ],
                ComplaintStatus.Reported
                    or ComplaintStatus.Assigned
                    or ComplaintStatus.InProgress
                    or ComplaintStatus.Closed
                    or ComplaintStatus.Rejected => [ComplaintAction.SoftDelete],
                _ => Array.Empty<ComplaintAction>(),
            },
            _ => Array.Empty<ComplaintAction>(),
        };
    }

    public static ComplaintTransition Require(ComplaintAction action, ComplaintStatus status)
    {
        foreach (var transition in _transitions)
        {
            if (transition.Action == action && transition.FromStatus == status)
            {
                return transition;
            }
        }

        var conflict = ConflictCodeFor(action);
        throw new ConflictException(conflict);
    }

    public static bool TryGet(ComplaintAction action, ComplaintStatus status, out ComplaintTransition? transition)
    {
        foreach (var candidate in _transitions)
        {
            if (candidate.Action == action && candidate.FromStatus == status)
            {
                transition = candidate;
                return true;
            }
        }

        transition = null;
        return false;
    }

    private static ErrorCode ConflictCodeFor(ComplaintAction action) =>
        action switch
        {
            ComplaintAction.Assign or ComplaintAction.Reassign => ErrorCodes.AssignStatusConflict,
            ComplaintAction.Reject => ErrorCodes.RejectStatusConflict,
            _ => ErrorCodes.StatusConflict,
        };
}
