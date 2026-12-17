using System.Data.Common;
using System.Globalization;
using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>IMP-064: every CHECK, unique key and foreign key rejects a violating SQL write.</summary>
[Collection("civicpulse-db")]
public sealed class ConstraintViolationTests
{
    private readonly DatabaseFixture _fixture;

    public ConstraintViolationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [Trait("Req", "IMP-064")]
    [Trait("Req", "VC-04")]
    [MemberData(nameof(CheckCases))]
    public async Task Check_constraint_rejects_violating_row(string name, Func<DbConnection, Task> violate)
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var exception = await Assert.ThrowsAnyAsync<Exception>(() => violate(connection));
        Assert.True(
            MySqlErrorNumbers.TryGetNumber(exception, out var number) && number is 3819 or 4025 or 1062 or 1452 or 1048,
            $"{name}: unexpected {exception.GetType().Name} / {exception.Message}");
    }

    [Theory]
    [Trait("Req", "IMP-064")]
    [Trait("Req", "VC-03")]
    [InlineData("FK_categories_departments", "INSERT INTO categories (id, code, name, department_id, icon_code, target_hours) VALUES (9001, 'X', 'X', 99999, 'x', 1)")]
    [InlineData("FK_users_departments", "INSERT INTO users (email, password_hash, display_name, role, enabled, department_id, language, theme, created_at, updated_at) VALUES ('fk-u@ex.com', '!', 'N', 'OFFICER', 1, 99999, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")]
    public async Task Foreign_key_rejects_missing_parent(string name, string sql)
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        var exception = await Assert.ThrowsAnyAsync<Exception>(() => command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
        Assert.True(MySqlErrorNumbers.TryGetNumber(exception, out var number) && number == 1452, name);
    }

    [Fact]
    [Trait("Req", "IMP-064")]
    public async Task Unique_and_remaining_foreign_keys_reject()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        await AssertRejectsAsync(connection, "INSERT INTO departments (id, code, name, enabled) VALUES (100, 'ROADS', 'Dup Roads', 1)");
        await AssertRejectsAsync(connection, "INSERT INTO categories (id, code, name, department_id, icon_code, target_hours) VALUES (100, 'ROADS', 'Dup', 1, 'x', 1)");

        var citizen = await SqlTestData.InsertCitizenAsync(
            connection, "ux@example.com", TestContext.Current.CancellationToken);
        await AssertRejectsAsync(
            connection,
            "INSERT INTO users (email, password_hash, display_name, role, enabled, language, theme, created_at, updated_at) VALUES ('ux@example.com', '!', 'N', 'CITIZEN', 1, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");

        var complaintId = await SqlTestData.InsertComplaintAsync(
            connection, citizen, "CP-2026-UXUNIQUE0001", cancellationToken: TestContext.Current.CancellationToken);
        await AssertRejectsAsync(
            connection,
            "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at) VALUES ('CP-2026-UXUNIQUE0001', 'T', 'D', 'A', 1, 1, 1, 1, "
            + citizen
            + ", '"
            + SqlTestData.Fingerprint
            + "', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");

        // Remaining FKs that need parent rows.
        await AssertRejectsAsync(
            connection,
            "INSERT INTO login_sessions (id, user_id, created_at, expires_at) VALUES ('00000000-0000-0000-0000-000000000001', 99999, UTC_TIMESTAMP(6), DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 HOUR))");
        await AssertRejectsAsync(
            connection,
            "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at) VALUES ('CP-2026-FKREP0000001', 'T', 'D', 'A', 1, 1, 1, 1, 99999, '"
            + SqlTestData.Fingerprint
            + "', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
        await AssertRejectsAsync(
            connection,
            "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES (99999, 'REPORTED', NULL, 'REPORTED', "
            + citizen
            + ", 'SYSTEM', UTC_TIMESTAMP(6))");
        await AssertRejectsAsync(
            connection,
            "INSERT INTO complaint_evidence (complaint_id, purpose, content_type, byte_size, width, height, created_at) VALUES (99999, 'ORIGINAL', 'image/jpeg', 10, 10, 10, UTC_TIMESTAMP(6))");
        await AssertRejectsAsync(
            connection,
            "INSERT INTO complaint_supports (complaint_id, citizen_id, created_at) VALUES (99999, "
            + citizen
            + ", UTC_TIMESTAMP(6))");
        await AssertRejectsAsync(
            connection,
            "INSERT INTO administration_events (event_code, actor_user_id, target_user_id, created_at) VALUES ('OFFICER_CREATED', 99999, "
            + citizen
            + ", UTC_TIMESTAMP(6))");
        await AssertRejectsAsync(
            connection,
            "INSERT INTO evidence_content (evidence_id, content) VALUES (99999, x'00')");

        // Valid counterpart (acceptance side of IMP-064): a legal citizen insert succeeds.
        // Do not insert into departments/categories — Respawn keeps those tables.
        var okUser = await SqlTestData.InsertCitizenAsync(
            connection, "ok-citizen@example.com", TestContext.Current.CancellationToken);
        Assert.True(okUser > 0);
        _ = complaintId;
    }

    public static TheoryData<string, Func<DbConnection, Task>> CheckCases() =>
        new()
        {
            {
                "CK_categories_target_hours_min",
                c => Exec(c, "INSERT INTO categories (id, code, name, department_id, icon_code, target_hours) VALUES (8001, 'BAD_H', 'Bad Hours', 1, 'x', 0)")
            },
            {
                "CK_users_role_values",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, language, theme, created_at, updated_at) VALUES ('role@ex.com', '!', 'N', 'GUEST', 1, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_users_language_values",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, language, theme, created_at, updated_at) VALUES ('lang@ex.com', '!', 'N', 'CITIZEN', 1, 'fr', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_users_theme_values",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, language, theme, created_at, updated_at) VALUES ('theme@ex.com', '!', 'N', 'CITIZEN', 1, 'en', 'neon', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_users_officer_department",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, department_id, language, theme, created_at, updated_at) VALUES ('off@ex.com', '!', 'N', 'OFFICER', 1, NULL, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_users_home_pair",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, home_latitude, language, theme, created_at, updated_at) VALUES ('home@ex.com', '!', 'N', 'CITIZEN', 1, 1.0, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_users_home_latitude_range",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, home_latitude, home_longitude, language, theme, created_at, updated_at) VALUES ('lat@ex.com', '!', 'N', 'CITIZEN', 1, 91, 0, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_users_home_longitude_range",
                c => Exec(c, "INSERT INTO users (email, password_hash, display_name, role, enabled, home_latitude, home_longitude, language, theme, created_at, updated_at) VALUES ('lon@ex.com', '!', 'N', 'CITIZEN', 1, 0, 181, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))")
            },
            {
                "CK_login_sessions_expiry",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "sess@ex.com");
                    await Exec(c, "INSERT INTO login_sessions (id, user_id, created_at, expires_at) VALUES ('11111111-1111-1111-1111-111111111111', "
                        + user
                        + ", UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaints_status_values",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "st@ex.com");
                    await Exec(c, ComplaintInsert(user, "CP-2026-BADSTATUS001", "PENDING", officer: "NULL"));
                }
            },
            {
                "CK_complaints_latitude_range",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "clat@ex.com");
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at) VALUES ('CP-2026-BADLAT000001', 'T', 'D', 'A', 95, 1, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaints_longitude_range",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "clon@ex.com");
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at) VALUES ('CP-2026-BADLON000001', 'T', 'D', 'A', 1, 200, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaints_officer_iff_assigned",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "offiff@ex.com");
                    var officer = await SqlTestData.InsertOfficerAsync(c, "offiff-o@ex.com", 1);
                    await Exec(
                        c,
                        ComplaintInsert(
                            user,
                            "CP-2026-OFFIFF000001",
                            "REPORTED",
                            officer.ToString(CultureInfo.InvariantCulture)));
                }
            },
            {
                "CK_complaints_resolved_at_required",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "resreq@ex.com");
                    var officer = await SqlTestData.InsertOfficerAsync(c, "resreq-o@ex.com", 1);
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, assigned_officer_id, zone_code, due_at, created_at, updated_at, resolved_at) VALUES ('CP-2026-RESREQ000001', 'T', 'D', 'A', 1, 1, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'RESOLVED', "
                        + officer
                        + ", 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6), NULL)");
                }
            },
            {
                "CK_complaints_closed_at_required",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "cloreq@ex.com");
                    var officer = await SqlTestData.InsertOfficerAsync(c, "cloreq-o@ex.com", 1);
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, assigned_officer_id, zone_code, due_at, created_at, updated_at, resolved_at, closed_at) VALUES ('CP-2026-CLOREQ000001', 'T', 'D', 'A', 1, 1, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'CLOSED', "
                        + officer
                        + ", 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6), NULL)");
                }
            },
            {
                "CK_complaints_closed_at_only_closed",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "cloonly@ex.com");
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at, closed_at) VALUES ('CP-2026-CLOONLY00001', 'T', 'D', 'A', 1, 1, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaints_resolved_at_only_resolved",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "resonly@ex.com");
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at, resolved_at) VALUES ('CP-2026-RESONLY00001', 'T', 'D', 'A', 1, 1, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaints_due_after_created",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "due@ex.com");
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at) VALUES ('CP-2026-DUEDUE0000001', 'T', 'D', 'A', 1, 1, 1, 1, "
                        + user
                        + ", '"
                        + SqlTestData.Fingerprint
                        + "', 0, 'REPORTED', 'Z', UTC_TIMESTAMP(6), DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaints_fingerprint_format",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "fp@ex.com");
                    await Exec(c, "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at) VALUES ('CP-2026-BADFP00000001', 'T', 'D', 'A', 1, 1, 1, 1, "
                        + user
                        + ", 'NOT_A_FINGERPRINT', 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_evidence_purpose",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evp@ex.com", "CP-2026-EVPURP000001");
                    _ = user;
                    await Exec(c, "INSERT INTO complaint_evidence (complaint_id, purpose, content_type, byte_size, width, height, created_at) VALUES ("
                        + complaint
                        + ", 'OTHER', 'image/jpeg', 10, 10, 10, UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_evidence_content_type",
                async c =>
                {
                    var (_, complaint) = await SeedComplaintAsync(c, "evc@ex.com", "CP-2026-EVCTYPE00001");
                    await Exec(c, "INSERT INTO complaint_evidence (complaint_id, purpose, content_type, byte_size, width, height, created_at) VALUES ("
                        + complaint
                        + ", 'ORIGINAL', 'image/gif', 10, 10, 10, UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_evidence_dimensions",
                async c =>
                {
                    var (_, complaint) = await SeedComplaintAsync(c, "evd@ex.com", "CP-2026-EVDIM0000001");
                    await Exec(c, "INSERT INTO complaint_evidence (complaint_id, purpose, content_type, byte_size, width, height, created_at) VALUES ("
                        + complaint
                        + ", 'ORIGINAL', 'image/jpeg', 10, 0, 10, UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_event_code",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evc2@ex.com", "CP-2026-EVECODE00001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES ("
                        + complaint
                        + ", 'NOPE', NULL, 'REPORTED', "
                        + user
                        + ", 'SYSTEM', UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_note_kind",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evnk@ex.com", "CP-2026-EVNOTEK00001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES ("
                        + complaint
                        + ", 'REPORTED', NULL, 'REPORTED', "
                        + user
                        + ", 'BOT', UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_from_status",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evfs@ex.com", "CP-2026-EVFROM000001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES ("
                        + complaint
                        + ", 'ASSIGNED', 'NOPE', 'ASSIGNED', "
                        + user
                        + ", 'USER', UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_to_status",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evts@ex.com", "CP-2026-EVTO00000001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES ("
                        + complaint
                        + ", 'REPORTED', NULL, 'NOPE', "
                        + user
                        + ", 'SYSTEM', UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_first_event",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evfe@ex.com", "CP-2026-EVFIRST00001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES ("
                        + complaint
                        + ", 'REPORTED', 'REPORTED', 'REPORTED', "
                        + user
                        + ", 'SYSTEM', UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_subject_name",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evsn@ex.com", "CP-2026-EVSUBJ000001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, subject_name, created_at) VALUES ("
                        + complaint
                        + ", 'ASSIGNED', 'REPORTED', 'ASSIGNED', "
                        + user
                        + ", 'USER', NULL, UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_complaint_events_note_kind_by_code",
                async c =>
                {
                    var (user, complaint) = await SeedComplaintAsync(c, "evnkc@ex.com", "CP-2026-EVNKCODE0001");
                    await Exec(c, "INSERT INTO complaint_events (complaint_id, event_code, from_status, to_status, actor_user_id, note_kind, created_at) VALUES ("
                        + complaint
                        + ", 'REPORTED', NULL, 'REPORTED', "
                        + user
                        + ", 'USER', UTC_TIMESTAMP(6))");
                }
            },
            {
                "CK_administration_events_event_code",
                async c =>
                {
                    var user = await SqlTestData.InsertCitizenAsync(c, "adm@ex.com");
                    await Exec(c, "INSERT INTO administration_events (event_code, actor_user_id, target_user_id, created_at) VALUES ('NOPE', "
                        + user
                        + ", "
                        + user
                        + ", UTC_TIMESTAMP(6))");
                }
            },
        };

    private static async Task<(long UserId, long ComplaintId)> SeedComplaintAsync(
        DbConnection connection,
        string email,
        string reference)
    {
        var user = await SqlTestData.InsertCitizenAsync(connection, email);
        var complaint = await SqlTestData.InsertComplaintAsync(connection, user, reference);
        return (user, complaint);
    }

    private static string ComplaintInsert(long userId, string reference, string status, string officer)
        => "INSERT INTO complaints (reference, title, description, address, latitude, longitude, category_id, department_id, reporter_id, reporter_fingerprint, anonymous, status, assigned_officer_id, zone_code, due_at, created_at, updated_at) VALUES ('"
            + reference
            + "', 'T', 'D', 'A', 1, 1, 1, 1, "
            + userId
            + ", '"
            + SqlTestData.Fingerprint
            + "', 0, '"
            + status
            + "', "
            + officer
            + ", 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))";

    private static async Task Exec(DbConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task AssertRejectsAsync(DbConnection connection, string sql)
    {
        var exception = await Assert.ThrowsAnyAsync<Exception>(() => Exec(connection, sql));
        Assert.True(
            MySqlErrorNumbers.TryGetNumber(exception, out var number)
            && number is 1062 or 1452 or 3819 or 4025 or 1048,
            exception.ToString());
    }
}
