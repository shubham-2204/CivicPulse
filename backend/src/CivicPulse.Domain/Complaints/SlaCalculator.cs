using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Complaints;

/// <summary>Due date and overdue checks (TRD 19, BR-SLA-02, 03, 07).</summary>
public static class SlaCalculator
{
    /// <summary>due_at = created_at + max(1, targetHours). Computed once at creation.</summary>
    public static DateTime DueAt(DateTime createdAtUtc, int targetHours) =>
        createdAtUtc.AddHours(Math.Max(1, targetHours));

    /// <summary>
    /// Overdue only for Reported, Assigned, In progress when now is strictly after dueAt.
    /// Exactly at dueAt is not overdue. Resolved, Closed, Rejected never are.
    /// </summary>
    public static bool IsOverdue(ComplaintStatus status, DateTime dueAtUtc, DateTime nowUtc)
    {
        if (status is not (ComplaintStatus.Reported or ComplaintStatus.Assigned or ComplaintStatus.InProgress))
        {
            return false;
        }

        return nowUtc > dueAtUtc;
    }
}
