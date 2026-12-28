using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class EvidenceContentConfiguration : IEntityTypeConfiguration<EvidenceContent>
{
    public void Configure(EntityTypeBuilder<EvidenceContent> builder)
    {
        builder.ToTable("evidence_content");

        builder.HasKey(content => content.EvidenceId);

        builder.Property(content => content.EvidenceId)
            .HasColumnName("evidence_id")
            .ValueGeneratedNever();

        builder.Property(content => content.Content)
            .HasColumnName("content")
            .HasColumnType("longblob")
            .IsRequired();

        builder.HasOne(content => content.Evidence)
            .WithOne()
            .HasForeignKey<EvidenceContent>(content => content.EvidenceId)
            .HasConstraintName("FK_evidence_content_complaint_evidence")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
