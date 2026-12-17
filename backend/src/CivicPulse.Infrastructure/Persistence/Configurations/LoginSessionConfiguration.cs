using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class LoginSessionConfiguration : IEntityTypeConfiguration<LoginSession>
{
    public void Configure(EntityTypeBuilder<LoginSession> builder)
    {
        builder.ToTable(
            "login_sessions",
            table => table.HasCheckConstraint(
                "CK_login_sessions_expiry",
                "expires_at > created_at"));

        builder.HasKey(session => session.Id);

        builder.Property(session => session.Id)
            .HasColumnName("id")
            .HasColumnType("char(36)")
            .IsFixedLength()
            .ValueGeneratedNever();

        builder.Property(session => session.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(session => session.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(session => session.ExpiresAt)
            .HasColumnName("expires_at")
            .IsRequired();

        builder.Property(session => session.RevokedAt)
            .HasColumnName("revoked_at");

        builder.HasIndex(session => session.UserId)
            .HasDatabaseName("IX_login_sessions_user_id");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .HasConstraintName("FK_login_sessions_users")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
