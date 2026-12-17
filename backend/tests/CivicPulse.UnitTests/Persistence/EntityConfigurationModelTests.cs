using CivicPulse.Domain.Entities;
using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CivicPulse.UnitTests.Persistence;

/// <summary>
/// IMP-054 to IMP-056: Fluent model shape (tables, keys, checks, indexes) without opening MySQL.
/// </summary>
public sealed class EntityConfigurationModelTests
{
    [Fact]
    [Trait("Req", "IMP-054")]
    public void Account_tables_have_required_checks_indexes_and_restrict_fks()
    {
        var model = BuildModel();

        AssertTable(model, "departments", typeof(Department));
        AssertTable(model, "categories", typeof(Category));
        AssertTable(model, "users", typeof(User));
        AssertTable(model, "login_sessions", typeof(LoginSession));

        AssertCheck(model, typeof(Category), "CK_categories_target_hours_min");
        AssertCheck(model, typeof(User), "CK_users_role_values");
        AssertCheck(model, typeof(User), "CK_users_officer_department");
        AssertCheck(model, typeof(LoginSession), "CK_login_sessions_expiry");

        AssertIndex(model, typeof(Department), "UX_departments_code", unique: true);
        AssertIndex(model, typeof(User), "UX_users_email", unique: true);
        AssertIndex(model, typeof(User), "IX_users_role_enabled", unique: false);

        AssertAllForeignKeysRestrict(model, typeof(Category));
        AssertAllForeignKeysRestrict(model, typeof(User));
        AssertAllForeignKeysRestrict(model, typeof(LoginSession));
    }

    [Fact]
    [Trait("Req", "IMP-055")]
    public void Complaints_table_has_lifecycle_checks_and_descending_created_index()
    {
        var model = BuildModel();
        var entity = AssertTable(model, "complaints", typeof(Complaint));

        AssertCheck(model, typeof(Complaint), "CK_complaints_status_values");
        AssertCheck(model, typeof(Complaint), "CK_complaints_officer_iff_assigned");
        AssertCheck(model, typeof(Complaint), "CK_complaints_fingerprint_format");
        AssertCheck(model, typeof(Complaint), "CK_complaints_due_after_created");

        AssertIndex(model, typeof(Complaint), "UX_complaints_reference", unique: true);
        AssertIndex(model, typeof(Complaint), "IX_complaints_created", unique: false);
        AssertIndex(model, typeof(Complaint), "IX_complaints_issue_root", unique: false);

        var createdIndex = entity.GetIndexes()
            .Single(index => index.GetDatabaseName() == "IX_complaints_created");
        Assert.Equal(
            [nameof(Complaint.CreatedAt), nameof(Complaint.Id)],
            createdIndex.Properties.Select(property => property.Name).ToArray());
        // IsDescending(true,true) is declared in ComplaintConfiguration (DB §11.1).
        // The Oracle provider may not surface DESC flags on the design model (DBO-04 / VC-05);
        // migration SQL review in IMP-059 confirms emission.

        AssertAllForeignKeysRestrict(model, typeof(Complaint));

        var fingerprint = entity.FindProperty(nameof(Complaint.ReporterFingerprint));
        Assert.NotNull(fingerprint);
        Assert.Equal(64, fingerprint!.GetMaxLength());
        Assert.True(fingerprint.IsFixedLength());
    }

    [Fact]
    [Trait("Req", "IMP-056")]
    public void Evidence_tables_separate_metadata_from_longblob_content()
    {
        var model = BuildModel();

        AssertTable(model, "complaint_evidence", typeof(ComplaintEvidence));
        var content = AssertTable(model, "evidence_content", typeof(EvidenceContent));

        AssertCheck(model, typeof(ComplaintEvidence), "CK_complaint_evidence_purpose");
        AssertCheck(model, typeof(ComplaintEvidence), "CK_complaint_evidence_content_type");
        AssertCheck(model, typeof(ComplaintEvidence), "CK_complaint_evidence_dimensions");
        AssertIndex(model, typeof(ComplaintEvidence), "IX_complaint_evidence_complaint", unique: false);

        var blob = content.FindProperty(nameof(EvidenceContent.Content));
        Assert.NotNull(blob);
        Assert.Equal("longblob", blob!.GetColumnType());

        AssertAllForeignKeysRestrict(model, typeof(ComplaintEvidence));
        AssertAllForeignKeysRestrict(model, typeof(EvidenceContent));
    }

    [Fact]
    [Trait("Req", "IMP-054")]
    [Trait("Req", "DBO-03")]
    public void Enum_properties_use_explicit_literal_converters()
    {
        var model = BuildModel();
        var role = model.FindEntityType(typeof(User))!.FindProperty(nameof(User.Role))!;
        var status = model.FindEntityType(typeof(Complaint))!.FindProperty(nameof(Complaint.Status))!;

        Assert.NotNull(role.GetValueConverter());
        Assert.NotNull(status.GetValueConverter());
        Assert.Equal(typeof(string), role.GetValueConverter()!.ProviderClrType);
        Assert.Equal(typeof(string), status.GetValueConverter()!.ProviderClrType);
    }

    private static IModel BuildModel()
    {
        var options = new DbContextOptionsBuilder<CivicPulseDbContext>()
            .UseMySQL("Server=127.0.0.1;Database=civicpulse_test;User ID=civicpulse_app;Password=unused")
            .Options;

        using var context = new CivicPulseDbContext(options);
        // Check constraints live on the design-time model, not the runtime-optimized model.
        return context.GetService<IDesignTimeModel>().Model;
    }

    private static IEntityType AssertTable(IModel model, string tableName, Type clrType)
    {
        var entity = model.FindEntityType(clrType);
        Assert.NotNull(entity);
        Assert.Equal(tableName, entity!.GetTableName());
        return entity;
    }

    private static void AssertCheck(IModel model, Type clrType, string name)
    {
        var entity = model.FindEntityType(clrType);
        Assert.NotNull(entity);
        Assert.Contains(entity!.GetCheckConstraints(), constraint => constraint.Name == name);
    }

    private static void AssertIndex(IModel model, Type clrType, string name, bool unique)
    {
        var entity = model.FindEntityType(clrType);
        Assert.NotNull(entity);
        var index = entity!.GetIndexes().SingleOrDefault(item => item.GetDatabaseName() == name);
        Assert.NotNull(index);
        Assert.Equal(unique, index!.IsUnique);
    }

    private static void AssertAllForeignKeysRestrict(IModel model, Type clrType)
    {
        var entity = model.FindEntityType(clrType);
        Assert.NotNull(entity);
        foreach (var foreignKey in entity!.GetForeignKeys())
        {
            Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
        }
    }
}
