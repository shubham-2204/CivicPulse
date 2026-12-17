using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class ComplaintSupportConfiguration : IEntityTypeConfiguration<ComplaintSupport>
{
    public void Configure(EntityTypeBuilder<ComplaintSupport> builder)
    {
        builder.ToTable("complaint_supports");

        builder.HasKey(item => new { item.ComplaintId, item.CitizenId });

        builder.Property(item => item.ComplaintId)
            .HasColumnName("complaint_id")
            .IsRequired();

        builder.Property(item => item.CitizenId)
            .HasColumnName("citizen_id")
            .IsRequired();

        builder.Property(item => item.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(item => item.CitizenId)
            .HasDatabaseName("IX_complaint_supports_citizen");

        builder.HasOne<Complaint>()
            .WithMany()
            .HasForeignKey(item => item.ComplaintId)
            .HasConstraintName("FK_complaint_supports_complaints")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.CitizenId)
            .HasConstraintName("FK_complaint_supports_users")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
