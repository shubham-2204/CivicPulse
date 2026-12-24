using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class ComplaintEvidenceConfiguration : IEntityTypeConfiguration<ComplaintEvidence>
{
    public void Configure(EntityTypeBuilder<ComplaintEvidence> builder)
    {
        builder.ToTable(
            "complaint_evidence",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_complaint_evidence_purpose",
                    "purpose IN ('ORIGINAL','REPAIR')");
                table.HasCheckConstraint(
                    "CK_complaint_evidence_content_type",
                    "content_type IN ('image/png','image/jpeg')");
                table.HasCheckConstraint(
                    "CK_complaint_evidence_dimensions",
                    "width > 0 AND height > 0 AND byte_size > 0");
            });

        builder.HasKey(evidence => evidence.Id);
        builder.Property(evidence => evidence.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(evidence => evidence.ComplaintId)
            .HasColumnName("complaint_id")
            .IsRequired();

        builder.Property(evidence => evidence.Purpose)
            .HasColumnName("purpose")
            .HasMaxLength(8)
            .HasConversion(
                StoredEnumConverter.For<EvidencePurpose>(
                    EvidencePurposeLiteral.ToLiteral,
                    EvidencePurposeLiteral.FromLiteral))
            .IsRequired();

        builder.Property(evidence => evidence.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(16)
            .HasConversion(
                StoredEnumConverter.For<ImageContentType>(
                    ImageContentTypeLiteral.ToLiteral,
                    ImageContentTypeLiteral.FromLiteral))
            .IsRequired();

        builder.Property(evidence => evidence.Width)
            .HasColumnName("width")
            .IsRequired();

        builder.Property(evidence => evidence.Height)
            .HasColumnName("height")
            .IsRequired();

        builder.Property(evidence => evidence.ByteSize)
            .HasColumnName("byte_size")
            .IsRequired();

        builder.Property(evidence => evidence.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(evidence => new { evidence.ComplaintId, evidence.Id })
            .HasDatabaseName("IX_complaint_evidence_complaint");

        builder.HasOne<Complaint>()
            .WithMany()
            .HasForeignKey(evidence => evidence.ComplaintId)
            .HasConstraintName("FK_complaint_evidence_complaints")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
