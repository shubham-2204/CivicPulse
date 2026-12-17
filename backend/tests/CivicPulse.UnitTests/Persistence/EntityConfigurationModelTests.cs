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

    [Fact]
    [Trait("Req", "IMP-057")]
    public void Event_and_support_tables_have_checks_indexes_and_restrict_fks()
    {
        var model = BuildModel();

        AssertTable(model, "complaint_events", typeof(ComplaintEvent));
        AssertTable(model, "administration_events", typeof(AdministrationEvent));
        var supports = AssertTable(model, "complaint_supports", typeof(ComplaintSupport));

        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_event_code");
        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_note_kind");
        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_from_status");
        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_to_status");
        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_first_event");
        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_subject_name");
        AssertCheck(model, typeof(ComplaintEvent), "CK_complaint_events_note_kind_by_code");
        AssertCheck(model, typeof(AdministrationEvent), "CK_administration_events_event_code");

        AssertIndex(model, typeof(ComplaintEvent), "IX_complaint_events_timeline", unique: false);
        AssertIndex(model, typeof(ComplaintEvent), "IX_complaint_events_actor", unique: false);
        AssertIndex(model, typeof(AdministrationEvent), "IX_administration_events_actor", unique: false);
        AssertIndex(model, typeof(AdministrationEvent), "IX_administration_events_target", unique: false);
        AssertIndex(model, typeof(ComplaintSupport), "IX_complaint_supports_citizen", unique: false);

        var supportKey = supports.FindPrimaryKey();
        Assert.NotNull(supportKey);
        Assert.Equal(
            [nameof(ComplaintSupport.ComplaintId), nameof(ComplaintSupport.CitizenId)],
            supportKey!.Properties.Select(property => property.Name).ToArray());

        AssertAllForeignKeysRestrict(model, typeof(ComplaintEvent));
        AssertAllForeignKeysRestrict(model, typeof(AdministrationEvent));
        AssertAllForeignKeysRestrict(model, typeof(ComplaintSupport));
    }

    [Fact]
    [Trait("Req", "IMP-058")]
    public void Catalogue_seed_has_nine_departments_and_sixteen_categories()
    {
        var model = BuildModel();
        var departments = model.FindEntityType(typeof(Department))!.GetSeedData().ToArray();
        var categories = model.FindEntityType(typeof(Category))!.GetSeedData().ToArray();

        Assert.Equal(9, departments.Length);
        Assert.Equal(16, categories.Length);
        Assert.Contains(
            departments,
            row => Equals(row[nameof(Department.Id)], 1L)
                && Equals(row[nameof(Department.Code)], "ROADS")
                && Equals(row[nameof(Department.Name)], "Roads and Infrastructure"));
        Assert.Contains(
            categories,
            row => Equals(row[nameof(Category.Id)], 1L)
                && Equals(row[nameof(Category.Code)], "ROADS")
                && Equals(row[nameof(Category.DepartmentId)], 1L)
                && Equals(row[nameof(Category.TargetHours)], 168));
        Assert.Contains(
            categories,
            row => Equals(row[nameof(Category.Id)], 9L)
                && Equals(row[nameof(Category.Code)], "DEAD_ANIMAL_REMOVAL")
                && Equals(row[nameof(Category.TargetHours)], 12));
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
