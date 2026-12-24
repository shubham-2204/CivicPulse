using CivicPulse.Domain.Enums;

namespace CivicPulse.Domain.Entities;

/// <summary>Complaint timeline row (DATABASE_SCHEMA §8.8). Append-only.</summary>
public sealed class ComplaintEvent
{
    private ComplaintEvent()
    {
    }

    public long Id { get; private set; }

    public long ComplaintId { get; private set; }

    public ComplaintEventCode EventCode { get; private set; }

    public ComplaintStatus? FromStatus { get; private set; }

    public ComplaintStatus ToStatus { get; private set; }

    public long ActorUserId { get; private set; }

    public string? Note { get; private set; }

    public NoteKind NoteKind { get; private set; }

    public string? SubjectName { get; private set; }

    public DateTime CreatedAt { get; private set; }

    internal static ComplaintEvent Create(
        long complaintId,
        ComplaintEventCode eventCode,
        ComplaintStatus? fromStatus,
        ComplaintStatus toStatus,
        long actorUserId,
        string? note,
        NoteKind noteKind,
        string? subjectName,
        DateTime createdAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(complaintId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(actorUserId);

        return new ComplaintEvent
        {
            ComplaintId = complaintId,
            EventCode = eventCode,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ActorUserId = actorUserId,
            Note = note,
            NoteKind = noteKind,
            SubjectName = subjectName,
            CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc),
        };
    }
}
