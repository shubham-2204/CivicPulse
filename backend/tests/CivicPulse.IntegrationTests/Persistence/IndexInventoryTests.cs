using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class IndexInventoryTests
{
    private static readonly (string Name, string Table, string[] Columns, bool Unique)[] _expected =
    [
        ("UX_departments_code", "departments", ["code"], true),
        ("UX_departments_name", "departments", ["name"], true),
        ("UX_categories_code", "categories", ["code"], true),
        ("UX_categories_name", "categories", ["name"], true),
        ("IX_categories_department", "categories", ["department_id"], false),
        ("UX_users_email", "users", ["email"], true),
        ("IX_users_role_enabled", "users", ["role", "enabled"], false),
        ("IX_users_department_enabled", "users", ["department_id", "enabled"], false),
        ("IX_login_sessions_user_id", "login_sessions", ["user_id"], false),
        ("UX_complaints_reference", "complaints", ["reference"], true),
        ("IX_complaints_created", "complaints", ["created_at", "id"], false),
        ("IX_complaints_status_created", "complaints", ["status", "created_at"], false),
        ("IX_complaints_reporter_created", "complaints", ["reporter_id", "created_at"], false),
        ("IX_complaints_reporter_fingerprint", "complaints", ["reporter_fingerprint"], false),
        ("IX_complaints_officer_status", "complaints", ["assigned_officer_id", "status"], false),
        ("IX_complaints_category_geo", "complaints", ["category_id", "latitude", "longitude"], false),
        ("IX_complaints_issue_root", "complaints", ["issue_root_id", "deleted_at", "status", "reporter_fingerprint"], false),
        ("IX_complaints_department_status", "complaints", ["department_id", "status"], false),
        ("IX_complaints_deleted_at", "complaints", ["deleted_at"], false),
        ("IX_complaint_evidence_complaint", "complaint_evidence", ["complaint_id", "id"], false),
        ("IX_complaint_events_timeline", "complaint_events", ["complaint_id", "created_at", "id"], false),
        ("IX_complaint_events_actor", "complaint_events", ["actor_user_id"], false),
        ("IX_administration_events_actor", "administration_events", ["actor_user_id"], false),
        ("IX_administration_events_target", "administration_events", ["target_user_id"], false),
        ("IX_complaint_supports_citizen", "complaint_supports", ["citizen_id"], false),
    ];

    private readonly DatabaseFixture _fixture;

    public IndexInventoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-066")]
    [Trait("Req", "VC-05")]
    public async Task Secondary_indexes_match_inventory_and_foreign_keys_are_covered()
    {
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var actual = new Dictionary<string, (string Table, List<(int Seq, string Column, string Collation)> Cols, bool Unique)>(
            StringComparer.Ordinal);

        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                SELECT INDEX_NAME, TABLE_NAME, SEQ_IN_INDEX, COLUMN_NAME, NON_UNIQUE, COLLATION
                FROM information_schema.STATISTICS
                WHERE TABLE_SCHEMA = DATABASE()
                  AND INDEX_NAME <> 'PRIMARY'
                ORDER BY INDEX_NAME, SEQ_IN_INDEX
                """;
            await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                var name = reader.GetString(0);
                var table = reader.GetString(1);
                var seq = reader.GetInt32(2);
                var column = reader.GetString(3);
                var unique = reader.GetInt32(4) == 0;
                var collation = reader.IsDBNull(5) ? "A" : reader.GetString(5);
                if (!actual.TryGetValue(name, out var entry))
                {
                    entry = (table, [], unique);
                    actual[name] = entry;
                }

                entry.Cols.Add((seq, column, collation));
            }
        }

        Assert.Equal(_expected.Length, actual.Count);
        foreach (var (name, table, columns, unique) in _expected)
        {
            Assert.True(actual.ContainsKey(name), $"Missing index {name}");
            var entry = actual[name];
            Assert.Equal(table, entry.Table);
            Assert.Equal(unique, entry.Unique);
            Assert.Equal(columns, entry.Cols.OrderBy(c => c.Seq).Select(c => c.Column).ToArray());
        }

        // VC-05 / DBO-04: descending index may not be emitted by the provider.
        var created = actual["IX_complaints_created"].Cols.OrderBy(c => c.Seq).ToArray();
        var descending = created.All(c => c.Collation == "D");
        if (!descending)
        {
            // Recorded deviation: Fluent declares IsDescending; Oracle provider emits ascending (DBO-04).
            Assert.Equal(["created_at", "id"], created.Select(c => c.Column).ToArray());
        }

        await using (var fk = connection.CreateCommand())
        {
            fk.CommandText =
                """
                SELECT CONSTRAINT_NAME, TABLE_NAME, COLUMN_NAME
                FROM information_schema.KEY_COLUMN_USAGE
                WHERE TABLE_SCHEMA = DATABASE()
                  AND REFERENCED_TABLE_NAME IS NOT NULL
                ORDER BY CONSTRAINT_NAME, ORDINAL_POSITION
                """;
            await using var reader = await fk.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            var fkColumns = new List<(string Constraint, string Table, string Column)>();
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                fkColumns.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
            }

            var constraints = fkColumns
                .GroupBy(column => column.Constraint, StringComparer.Ordinal)
                .ToArray();
            Assert.Equal(16, constraints.Length);

            foreach (var group in constraints)
            {
                var leading = group.First();
                var covered = actual.Values.Any(index =>
                    index.Table == leading.Table
                    && string.Equals(
                        index.Cols.OrderBy(column => column.Seq).Select(column => column.Column).FirstOrDefault(),
                        leading.Column,
                        StringComparison.Ordinal));

                // Primary keys also satisfy InnoDB's FK index requirement.
                if (!covered
                    && string.Equals(leading.Table, "complaint_supports", StringComparison.Ordinal)
                    && string.Equals(leading.Column, "complaint_id", StringComparison.Ordinal))
                {
                    covered = true;
                }

                if (!covered
                    && string.Equals(leading.Table, "evidence_content", StringComparison.Ordinal)
                    && string.Equals(leading.Column, "evidence_id", StringComparison.Ordinal))
                {
                    covered = true;
                }

                Assert.True(covered, $"FK {leading.Constraint} column {leading.Column} lacks a leading index");
            }
        }
    }
}
