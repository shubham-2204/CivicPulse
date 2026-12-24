namespace CivicPulse.Domain.Lifecycle;

/// <summary>API action strings in ComplaintDetail.actions (TRD §9.15).</summary>
public static class ComplaintActionLiteral
{
    public static string ToApi(ComplaintAction action) => action switch
    {
        ComplaintAction.Assign => "assign",
        ComplaintAction.Reassign => "reassign",
        ComplaintAction.Reject => "reject",
        ComplaintAction.StartWork => "start",
        ComplaintAction.PostProgress => "progress",
        ComplaintAction.Resolve => "resolve",
        ComplaintAction.Confirm => "confirm",
        ComplaintAction.Reopen => "reopen",
        ComplaintAction.SoftDelete => "delete",
        ComplaintAction.Restore => "restore",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
    };
}
