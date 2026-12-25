namespace CivicPulse.Domain.Lifecycle;

/// <summary>Lifecycle actions after creation. Submit is creation, not a transition.</summary>
public enum ComplaintAction
{
    Assign,
    Reassign,
    Reject,
    StartWork,
    PostProgress,
    Resolve,
    Confirm,
    Reopen,
    SoftDelete,
    Restore,
}
