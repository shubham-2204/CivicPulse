using CivicPulse.Domain.Entities;
using CivicPulse.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CivicPulse.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable(
            "categories",
            table => table.HasCheckConstraint(
                "CK_categories_target_hours_min",
                "target_hours >= 1"));

        builder.HasKey(category => category.Id);
        builder.Property(category => category.Id).HasColumnName("id").ValueGeneratedOnAdd();

        builder.Property(category => category.Code)
            .HasColumnName("code")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(category => category.Name)
            .HasColumnName("name")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(category => category.DepartmentId)
            .HasColumnName("department_id")
            .IsRequired();

        builder.Property(category => category.IconCode)
            .HasColumnName("icon_code")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(category => category.TargetHours)
            .HasColumnName("target_hours")
            .IsRequired();

        builder.HasIndex(category => category.Code)
            .IsUnique()
            .HasDatabaseName("UX_categories_code");

        builder.HasIndex(category => category.Name)
            .IsUnique()
            .HasDatabaseName("UX_categories_name");

        builder.HasIndex(category => category.DepartmentId)
            .HasDatabaseName("IX_categories_department");

        builder.HasOne<Department>()
            .WithMany()
            .HasForeignKey(category => category.DepartmentId)
            .HasConstraintName("FK_categories_departments")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(CatalogueSeed.Categories);
    }
}
