using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(
            "users",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_users_role_values",
                    "role IN ('CITIZEN','OFFICER','ADMINISTRATOR')");
                table.HasCheckConstraint(
                    "CK_users_language_values",
                    "language IN ('en','hi')");
                table.HasCheckConstraint(
                    "CK_users_theme_values",
                    "theme IN ('light','dark','system')");
                table.HasCheckConstraint(
                    "CK_users_officer_department",
                    "(role = 'OFFICER') = (department_id IS NOT NULL)");
                table.HasCheckConstraint(
                    "CK_users_home_pair",
                    "(home_latitude IS NULL) = (home_longitude IS NULL)");
                table.HasCheckConstraint(
                    "CK_users_home_latitude_range",
                    "home_latitude BETWEEN -90 AND 90");
                table.HasCheckConstraint(
                    "CK_users_home_longitude_range",
                    "home_longitude BETWEEN -180 AND 180");
            });

        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(user => user.Email)
            .HasColumnName("email")
            .HasMaxLength(190)
            .IsRequired();

        builder.Property(user => user.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(user => user.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(user => user.Role)
            .HasColumnName("role")
            .HasMaxLength(16)
            .HasConversion(StoredEnumConverter.For<UserRole>(UserRoleLiteral.ToLiteral, UserRoleLiteral.FromLiteral))
            .IsRequired();

        builder.Property(user => user.Enabled)
            .HasColumnName("enabled")
            .IsRequired();

        builder.Property(user => user.DepartmentId)
            .HasColumnName("department_id");

        builder.Property(user => user.DateOfBirth)
            .HasColumnName("date_of_birth")
            .HasColumnType("date")
            .HasConversion(
                value => value.HasValue ? value.Value.ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
                value => value.HasValue ? DateOnly.FromDateTime(DateTime.SpecifyKind(value.Value, DateTimeKind.Unspecified)) : null);

        builder.Property(user => user.Phone)
            .HasColumnName("phone")
            .HasMaxLength(24);

        builder.Property(user => user.Address)
            .HasColumnName("address")
            .HasMaxLength(250);

        builder.Property(user => user.City)
            .HasColumnName("city")
            .HasMaxLength(80);

        builder.Property(user => user.PostalCode)
            .HasColumnName("postal_code")
            .HasMaxLength(16);

        builder.Property(user => user.Neighbourhood)
            .HasColumnName("neighbourhood")
            .HasMaxLength(100);

        builder.Property(user => user.HomeLatitude)
            .HasColumnName("home_latitude");

        builder.Property(user => user.HomeLongitude)
            .HasColumnName("home_longitude");

        // Store defaults 'en' / 'system' (TA-16) via converted CLR defaults + ValueGeneratedNever
        // so the application value is always sent (DATABASE_SCHEMA §14.3 / §14.5).
        builder.Property(user => user.Language)
            .HasColumnName("language")
            .HasColumnType("char(2)")
            .IsFixedLength()
            .HasMaxLength(2)
            .HasConversion(StoredEnumConverter.For<Language>(LanguageLiteral.ToLiteral, LanguageLiteral.FromLiteral))
            .HasDefaultValue(Language.English)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(user => user.Theme)
            .HasColumnName("theme")
            .HasMaxLength(8)
            .HasConversion(
                StoredEnumConverter.For<ThemePreference>(ThemePreferenceLiteral.ToLiteral, ThemePreferenceLiteral.FromLiteral))
            .HasDefaultValue(ThemePreference.System)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(user => user.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(user => user.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.HasIndex(user => user.Email)
            .IsUnique()
            .HasDatabaseName("UX_users_email");

        builder.HasIndex(user => new { user.Role, user.Enabled })
            .HasDatabaseName("IX_users_role_enabled");

        builder.HasIndex(user => new { user.DepartmentId, user.Enabled })
            .HasDatabaseName("IX_users_department_enabled");

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(user => user.DepartmentId)
            .HasConstraintName("FK_users_departments")
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(false);
    }
}
