using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Lifecycle;

/// <summary>
/// Builds the single complaint_events row for a transition (DATABASE_SCHEMA §8.8; TRD §13.6).
/// </summary>
public static class ComplaintEventWriter
{
    public const string ReportedNamedNote = "Report submitted for review.";
    public const string ReportedAnonymousNote = "Anonymous report submitted for review.";
    public const string CitizenConfirmedNote = "Citizen verified the repair and closed the report.";
    public const string DeletedNote = "Report moved to deleted reports by its citizen.";
    public const string RestoredNote = "Report restored by its citizen.";

    public static ComplaintEvent Create(
        long complaintId,
        ComplaintTransition transition,
        long actorUserId,
        DateTime utcNow,
        string? userNote = null,
        string? subjectName = null,
        bool anonymous = false)
    {
        ArgumentNullException.ThrowIfNull(transition);

        var noteKind = IsSystemEvent(transition.EventCode) ? NoteKind.System : NoteKind.User;
        var note = noteKind == NoteKind.System
            ? SystemNote(transition.EventCode, anonymous)
            : TrimUserNote(userNote);

        string? subject = null;
        if (transition.EventCode is ComplaintEventCode.Assigned or ComplaintEventCode.Reassigned)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(subjectName);
            subject = subjectName.Trim();
            // subject_name VARCHAR(80) (DATABASE_SCHEMA §8.8).
            if (subject.Length > 80)
            {
                subject = subject[..80];
            }
        }

        return ComplaintEvent.Create(
            complaintId,
            transition.EventCode,
            fromStatus: transition.FromStatus == transition.ToStatus
                && transition.EventCode is ComplaintEventCode.Deleted or ComplaintEventCode.Restored
                    ? transition.ToStatus
                    : transition.EventCode == ComplaintEventCode.Reported
                        ? null
                        : transition.FromStatus,
            toStatus: transition.ToStatus,
            actorUserId,
            note,
            noteKind,
            subject,
            utcNow);
    }

    /// <summary>T-01 REPORTED event (creation path; not a state-machine transition).</summary>
    public static ComplaintEvent CreateReported(
        long complaintId,
        long actorUserId,
        DateTime utcNow,
        bool anonymous)
    {
        return ComplaintEvent.Create(
            complaintId,
            ComplaintEventCode.Reported,
            fromStatus: null,
            toStatus: ComplaintStatus.Reported,
            actorUserId,
            SystemNote(ComplaintEventCode.Reported, anonymous),
            NoteKind.System,
            subjectName: null,
            utcNow);
    }

    private static string? TrimUserNote(string? userNote) =>
        string.IsNullOrWhiteSpace(userNote) ? null : userNote.Trim();

    private static bool IsSystemEvent(ComplaintEventCode code) =>
        code is ComplaintEventCode.Reported
            or ComplaintEventCode.CitizenConfirmed
            or ComplaintEventCode.Deleted
            or ComplaintEventCode.Restored;

    private static string SystemNote(ComplaintEventCode code, bool anonymous) =>
        code switch
        {
            ComplaintEventCode.Reported => anonymous ? ReportedAnonymousNote : ReportedNamedNote,
            ComplaintEventCode.CitizenConfirmed => CitizenConfirmedNote,
            ComplaintEventCode.Deleted => DeletedNote,
            ComplaintEventCode.Restored => RestoredNote,
            _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
        };
}
