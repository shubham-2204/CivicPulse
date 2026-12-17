namespace CivicPulse.Domain.Entities;

/// <summary>Complaint timeline row (DATABASE_SCHEMA §8.8). Append-only; Fluent config is IMP-057.</summary>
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
}
