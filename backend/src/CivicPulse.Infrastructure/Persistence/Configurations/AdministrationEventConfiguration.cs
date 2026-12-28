using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class AdministrationEventConfiguration : IEntityTypeConfiguration<AdministrationEvent>
{
    public void Configure(EntityTypeBuilder<AdministrationEvent> builder)
    {
        builder.ToTable(
            "administration_events",
            table => table.HasCheckConstraint(
                "CK_administration_events_event_code",
                "event_code IN ('OFFICER_CREATED','OFFICER_ENABLED','OFFICER_DISABLED')"));

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(item => item.EventCode)
            .HasColumnName("event_code")
            .HasMaxLength(32)
            .HasConversion(
                StoredEnumConverter.For<AdministrationEventCode>(
                    AdministrationEventCodeLiteral.ToLiteral,
                    AdministrationEventCodeLiteral.FromLiteral))
            .IsRequired();

        builder.Property(item => item.ActorUserId)
            .HasColumnName("actor_user_id")
            .IsRequired();

        builder.Property(item => item.TargetUserId)
            .HasColumnName("target_user_id")
            .IsRequired();

        builder.Property(item => item.Note)
            .HasColumnName("note")
            .HasMaxLength(400);

        builder.Property(item => item.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(item => item.ActorUserId)
            .HasDatabaseName("IX_administration_events_actor");

        builder.HasIndex(item => item.TargetUserId)
            .HasDatabaseName("IX_administration_events_target");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.ActorUserId)
            .HasConstraintName("FK_administration_events_actor")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(item => item.TargetUserId)
            .HasConstraintName("FK_administration_events_target")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
