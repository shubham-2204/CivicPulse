using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class ComplaintConfiguration : IEntityTypeConfiguration<Complaint>
{
    public void Configure(EntityTypeBuilder<Complaint> builder)
    {
        builder.ToTable(
            "complaints",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_complaints_status_values",
                    "status IN ('REPORTED','ASSIGNED','IN_PROGRESS','RESOLVED','CLOSED','REJECTED')");
                table.HasCheckConstraint(
                    "CK_complaints_latitude_range",
                    "latitude BETWEEN -90 AND 90");
                table.HasCheckConstraint(
                    "CK_complaints_longitude_range",
                    "longitude BETWEEN -180 AND 180");
                table.HasCheckConstraint(
                    "CK_complaints_officer_iff_assigned",
                    "(status IN ('REPORTED','REJECTED')) = (assigned_officer_id IS NULL)");
                table.HasCheckConstraint(
                    "CK_complaints_resolved_at_required",
                    "status NOT IN ('RESOLVED','CLOSED') OR resolved_at IS NOT NULL");
                table.HasCheckConstraint(
                    "CK_complaints_closed_at_required",
                    "status <> 'CLOSED' OR closed_at IS NOT NULL");
                table.HasCheckConstraint(
                    "CK_complaints_closed_at_only_closed",
                    "closed_at IS NULL OR status = 'CLOSED'");
                table.HasCheckConstraint(
                    "CK_complaints_resolved_at_only_resolved",
                    "resolved_at IS NULL OR status IN ('RESOLVED','CLOSED')");
                table.HasCheckConstraint(
                    "CK_complaints_due_after_created",
                    "due_at > created_at");
                table.HasCheckConstraint(
                    "CK_complaints_fingerprint_format",
                    "REGEXP_LIKE(reporter_fingerprint, '^[0-9a-f]{64}$', 'c')");
            });

        builder.HasKey(complaint => complaint.Id);
        builder.Property(complaint => complaint.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(complaint => complaint.Reference)
            .HasColumnName("reference")
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(complaint => complaint.Title)
            .HasColumnName("title")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(complaint => complaint.Description)
            .HasColumnName("description")
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(complaint => complaint.Address)
            .HasColumnName("address")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(complaint => complaint.Latitude)
            .HasColumnName("latitude")
            .IsRequired();

        builder.Property(complaint => complaint.Longitude)
            .HasColumnName("longitude")
            .IsRequired();

        builder.Property(complaint => complaint.CategoryId)
            .HasColumnName("category_id")
            .IsRequired();

        builder.Property(complaint => complaint.DepartmentId)
            .HasColumnName("department_id")
            .IsRequired();

        builder.Property(complaint => complaint.ReporterId)
            .HasColumnName("reporter_id")
            .IsRequired();

        builder.Property(complaint => complaint.ReporterFingerprint)
            .HasColumnName("reporter_fingerprint")
            .HasColumnType("char(64)")
            .IsFixedLength()
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(complaint => complaint.Anonymous)
            .HasColumnName("anonymous")
            .HasDefaultValue(false)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(complaint => complaint.Status)
            .HasColumnName("status")
            .HasMaxLength(16)
            .HasConversion(
                StoredEnumConverter.For<ComplaintStatus>(
                    ComplaintStatusLiteral.ToLiteral,
                    ComplaintStatusLiteral.FromLiteral))
            .IsRequired();

        builder.Property(complaint => complaint.AssignedOfficerId)
            .HasColumnName("assigned_officer_id");

        builder.Property(complaint => complaint.ZoneCode)
            .HasColumnName("zone_code")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(complaint => complaint.DueAt)
            .HasColumnName("due_at")
            .IsRequired();

        builder.Property(complaint => complaint.IssueRootId)
            .HasColumnName("issue_root_id");

        builder.Property(complaint => complaint.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(complaint => complaint.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.Property(complaint => complaint.ResolvedAt)
            .HasColumnName("resolved_at");

        builder.Property(complaint => complaint.ClosedAt)
            .HasColumnName("closed_at");

        builder.Property(complaint => complaint.DeletedAt)
            .HasColumnName("deleted_at");

        builder.HasIndex(complaint => complaint.Reference)
            .IsUnique()
            .HasDatabaseName("UX_complaints_reference");

        builder.HasIndex(complaint => new { complaint.CreatedAt, complaint.Id })
            .IsDescending(true, true)
            .HasDatabaseName("IX_complaints_created");

        builder.HasIndex(complaint => new { complaint.Status, complaint.CreatedAt })
            .HasDatabaseName("IX_complaints_status_created");

        builder.HasIndex(complaint => new { complaint.ReporterId, complaint.CreatedAt })
            .HasDatabaseName("IX_complaints_reporter_created");

        builder.HasIndex(complaint => complaint.ReporterFingerprint)
            .HasDatabaseName("IX_complaints_reporter_fingerprint");

        builder.HasIndex(complaint => new { complaint.AssignedOfficerId, complaint.Status })
            .HasDatabaseName("IX_complaints_officer_status");

        builder.HasIndex(complaint => new { complaint.CategoryId, complaint.Latitude, complaint.Longitude })
            .HasDatabaseName("IX_complaints_category_geo");

        builder.HasIndex(complaint => new
        {
            complaint.IssueRootId,
            complaint.DeletedAt,
            complaint.Status,
            complaint.ReporterFingerprint,
        })
            .HasDatabaseName("IX_complaints_issue_root");

        builder.HasIndex(complaint => new { complaint.DepartmentId, complaint.Status })
            .HasDatabaseName("IX_complaints_department_status");

        builder.HasIndex(complaint => complaint.DeletedAt)
            .HasDatabaseName("IX_complaints_deleted_at");

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(complaint => complaint.CategoryId)
            .HasConstraintName("FK_complaints_categories")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(complaint => complaint.DepartmentId)
            .HasConstraintName("FK_complaints_departments")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(complaint => complaint.ReporterId)
            .HasConstraintName("FK_complaints_reporter")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(complaint => complaint.AssignedOfficerId)
            .HasConstraintName("FK_complaints_assigned_officer")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);

        builder.HasOne<Complaint>()
            .WithMany()
            .HasForeignKey(complaint => complaint.IssueRootId)
            .HasConstraintName("FK_complaints_issue_root")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
    }
}
