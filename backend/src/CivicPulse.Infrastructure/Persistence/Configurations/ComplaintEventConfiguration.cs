using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class ComplaintEventConfiguration : IEntityTypeConfiguration<ComplaintEvent>
{
    public void Configure(EntityTypeBuilder<ComplaintEvent> builder)
    {
        builder.ToTable(
            "complaint_events",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_complaint_events_event_code",
                    "event_code IN ('REPORTED','ASSIGNED','REASSIGNED','REJECTED','WORK_STARTED','PROGRESS_UPDATE','REPAIR_SUBMITTED','CITIZEN_CONFIRMED','REOPENED','DELETED','RESTORED')");
                table.HasCheckConstraint(
                    "CK_complaint_events_note_kind",
                    "note_kind IN ('USER','SYSTEM')");
                table.HasCheckConstraint(
                    "CK_complaint_events_from_status",
                    "from_status IS NULL OR from_status IN ('REPORTED','ASSIGNED','IN_PROGRESS','RESOLVED','CLOSED','REJECTED')");
                table.HasCheckConstraint(
                    "CK_complaint_events_to_status",
                    "to_status IN ('REPORTED','ASSIGNED','IN_PROGRESS','RESOLVED','CLOSED','REJECTED')");
                table.HasCheckConstraint(
                    "CK_complaint_events_first_event",
                    "(event_code = 'REPORTED') = (from_status IS NULL)");
                table.HasCheckConstraint(
                    "CK_complaint_events_subject_name",
                    "(event_code IN ('ASSIGNED','REASSIGNED')) = (subject_name IS NOT NULL)");
                table.HasCheckConstraint(
                    "CK_complaint_events_note_kind_by_code",
                    "(event_code IN ('REPORTED','CITIZEN_CONFIRMED','DELETED','RESTORED')) = (note_kind = 'SYSTEM')");
            });

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(item => item.ComplaintId)
            .HasColumnName("complaint_id")
            .IsRequired();

        builder.Property(item => item.EventCode)
            .HasColumnName("event_code")
            .HasMaxLength(32)
            .HasConversion(
                StoredEnumConverter.For<ComplaintEventCode>(
                    ComplaintEventCodeLiteral.ToLiteral,
                    ComplaintEventCodeLiteral.FromLiteral))
            .IsRequired();

        builder.Property(item => item.FromStatus)
            .HasColumnName("from_status")
            .HasMaxLength(16)
            .HasConversion(
                StoredEnumConverter.ForNullable<ComplaintStatus>(
                    ComplaintStatusLiteral.ToLiteral,
                    ComplaintStatusLiteral.FromLiteral));

        builder.Property(item => item.ToStatus)
            .HasColumnName("to_status")
            .HasMaxLength(16)
            .HasConversion(
                StoredEnumConverter.For<ComplaintStatus>(
                    ComplaintStatusLiteral.ToLiteral,
                    ComplaintStatusLiteral.FromLiteral))
            .IsRequired();

        builder.Property(item => item.ActorUserId)
            .HasColumnName("actor_user_id")
            .IsRequired();

        builder.Property(item => item.Note)
            .HasColumnName("note")
            .HasMaxLength(1000);

        builder.Property(item => item.NoteKind)
            .HasColumnName("note_kind")
            .HasMaxLength(8)
            .HasConversion(StoredEnumConverter.For<NoteKind>(NoteKindLiteral.ToLiteral, NoteKindLiteral.FromLiteral))
            .IsRequired();

        builder.Property(item => item.SubjectName)
            .HasColumnName("subject_name")
            .HasMaxLength(80);

        builder.Property(item => item.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(item => new { item.ComplaintId, item.CreatedAt, item.Id })
            .HasDatabaseName("IX_complaint_events_timeline");

        builder.HasIndex(item => item.ActorUserId)
            .HasDatabaseName("IX_complaint_events_actor");

        builder.HasOne<Complaint>()
            .WithMany()
            .HasForeignKey(item => item.ComplaintId)
            .HasConstraintName("FK_complaint_events_complaints")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.ActorUserId)
            .HasConstraintName("FK_complaint_events_actor")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
