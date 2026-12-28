using CivicPulse.Domain.Entities;
using CivicPulse.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("departments");

        builder.HasKey(department => department.Id);
        builder.Property(department => department.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(department => department.Code)
            .HasColumnName("code")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(department => department.Name)
            .HasColumnName("name")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(department => department.Enabled)
            .HasColumnName("enabled")
            .IsRequired();

        builder.HasIndex(department => department.Code)
            .IsUnique()
            .HasDatabaseName("UX_departments_code");

        builder.HasIndex(department => department.Name)
            .IsUnique()
            .HasDatabaseName("UX_departments_name");

        builder.HasData(CatalogueSeed.Departments);
    }
}
