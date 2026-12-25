namespace CivicPulse.Domain.Enums;

public enum ComplaintEventCode
{
    Reported,
    Assigned,
    Reassigned,
    Rejected,
    WorkStarted,
    ProgressUpdate,
    RepairSubmitted,
    CitizenConfirmed,
    Reopened,
    Deleted,
    Restored,
}

public static class ComplaintEventCodeLiteral
{
    private static readonly StoredLiteralMap<ComplaintEventCode> _map = new(
    [
        (ComplaintEventCode.Reported, "REPORTED"),
        (ComplaintEventCode.Assigned, "ASSIGNED"),
        (ComplaintEventCode.Reassigned, "REASSIGNED"),
        (ComplaintEventCode.Rejected, "REJECTED"),
        (ComplaintEventCode.WorkStarted, "WORK_STARTED"),
        (ComplaintEventCode.ProgressUpdate, "PROGRESS_UPDATE"),
        (ComplaintEventCode.RepairSubmitted, "REPAIR_SUBMITTED"),
        (ComplaintEventCode.CitizenConfirmed, "CITIZEN_CONFIRMED"),
        (ComplaintEventCode.Reopened, "REOPENED"),
        (ComplaintEventCode.Deleted, "DELETED"),
        (ComplaintEventCode.Restored, "RESTORED"),
    ]);

    public static IReadOnlyList<string> All => _map.All;

    public static string ToLiteral(ComplaintEventCode code) => _map.ToLiteral(code);

    public static ComplaintEventCode FromLiteral(string literal) => _map.FromLiteral(literal);
}
