namespace CivicPulse.Domain.Lifecycle;

/// <summary>Lifecycle actions T-02 to T-11 (PRD §8.3; TRD §14.4). Submit (T-01) is creation, not a transition.</summary>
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
