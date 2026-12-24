using System.Globalization;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class MappingRoundTripTests
{
    private readonly DatabaseFixture _fixture;

    public MappingRoundTripTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-065")]
    [Trait("Req", "VC-12")]
    public async Task Enum_literals_round_trip_as_database_strings()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var userId = await SqlTestData.InsertCitizenAsync(connection, "enum@example.com", TestContext.Current.CancellationToken);
        var complaintId = await SqlTestData.InsertComplaintAsync(
            connection, userId, "CP-2026-ENUMROUND001", "ASSIGNED",
            await SqlTestData.InsertOfficerAsync(connection, "enum-o@example.com", 1, TestContext.Current.CancellationToken),
            cancellationToken: TestContext.Current.CancellationToken);

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT role, language, theme FROM users WHERE id = @id";
            SqlTestData.Add(command, "@id", userId);
            await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
            Assert.Equal("CITIZEN", reader.GetString(0));
            Assert.Equal("en", reader.GetString(1));
            Assert.Equal("system", reader.GetString(2));
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT status FROM complaints WHERE id = @id";
            SqlTestData.Add(command, "@id", complaintId);
            Assert.Equal("ASSIGNED", await command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
        }

        var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, TestContext.Current.CancellationToken);
        Assert.Equal(UserRole.Citizen, user.Role);
        Assert.Equal(Language.English, user.Language);
        Assert.Equal(ThemePreference.System, user.Theme);
    }

    [Fact]
    [Trait("Req", "IMP-065")]
    [Trait("Req", "VC-13")]
    public async Task Boolean_columns_store_explicit_values_without_surprise_defaults()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var userId = await SqlTestData.InsertCitizenAsync(connection, "bool@example.com", TestContext.Current.CancellationToken);
        await using (var disable = connection.CreateCommand())
        {
            disable.CommandText = "UPDATE users SET enabled = 0 WHERE id = @id";
            SqlTestData.Add(disable, "@id", userId);
            await disable.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        var complaintId = await SqlTestData.InsertComplaintAsync(
            connection, userId, "CP-2026-BOOLROUND001", cancellationToken: TestContext.Current.CancellationToken);

        await using (var anon = connection.CreateCommand())
        {
            anon.CommandText = "UPDATE complaints SET anonymous = 1 WHERE id = @id";
            SqlTestData.Add(anon, "@id", complaintId);
            await anon.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT enabled FROM users WHERE id = @id";
            SqlTestData.Add(command, "@id", userId);
            Assert.Equal(0, Convert.ToInt32(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken), CultureInfo.InvariantCulture));
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT anonymous FROM complaints WHERE id = @id";
            SqlTestData.Add(command, "@id", complaintId);
            Assert.Equal(1, Convert.ToInt32(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken), CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    [Trait("Req", "IMP-065")]
    [Trait("Req", "VC-14")]
    public async Task DateTime6_and_DateOnly_round_trip()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        // datetime(6) stores microseconds; keep Kind UTC for the converter.
        var stamp = new DateTime(2026, 3, 15, 10, 20, 30, 123, DateTimeKind.Utc).AddTicks(4000);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                INSERT INTO users
                  (email, password_hash, display_name, role, enabled, date_of_birth, language, theme, created_at, updated_at)
                VALUES
                  ('dt@example.com', '!', 'N', 'CITIZEN', 1, '2000-01-02', 'en', 'system', @created, @created);
                SELECT LAST_INSERT_ID();
                """;
            SqlTestData.Add(command, "@created", stamp);
            var id = Convert.ToInt64(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken), CultureInfo.InvariantCulture);

            var user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == id, TestContext.Current.CancellationToken);
            Assert.Equal(new DateOnly(2000, 1, 2), user.DateOfBirth);
            Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
            Assert.Equal(stamp, user.CreatedAt);
        }
    }

    [Fact]
    [Trait("Req", "IMP-065")]
    [Trait("Req", "VC-15")]
    public async Task Evidence_blob_round_trips_near_5_mib_and_over_16_mib()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var (_, complaintId) = await SeedAsync(connection, "blob@example.com", "CP-2026-BLOBROUND001");
        await RoundTripBlobAsync(connection, complaintId, size: 5 * 1024 * 1024);
        await RoundTripBlobAsync(connection, complaintId, size: 17 * 1024 * 1024);
    }

    [Fact]
    [Trait("Req", "IMP-065")]
    [Trait("Req", "VC-16")]
    public async Task Email_and_reference_lookups_are_case_insensitive_with_significant_trailing_spaces()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var userId = await SqlTestData.InsertCitizenAsync(connection, "Case.User@Example.com", TestContext.Current.CancellationToken);
        var complaintId = await SqlTestData.InsertComplaintAsync(
            connection, userId, "CP-2026-CaseRef00001", cancellationToken: TestContext.Current.CancellationToken);

        var byEmail = await db.Users.AsNoTracking()
            .SingleAsync(u => u.Email == "case.user@example.com", TestContext.Current.CancellationToken);
        Assert.Equal(userId, byEmail.Id);

        // Trailing spaces are significant under 0900_as_ci (NO PAD): padded value must not match.
        var padded = await db.Users.AsNoTracking()
            .CountAsync(u => u.Email == "Case.User@Example.com ", TestContext.Current.CancellationToken);
        Assert.Equal(0, padded);

        var byReference = await db.Complaints.AsNoTracking()
            .SingleAsync(c => c.Reference == "cp-2026-caseref00001", TestContext.Current.CancellationToken);
        Assert.Equal(complaintId, byReference.Id);
    }

    [Fact]
    [Trait("Req", "IMP-065")]
    [Trait("Req", "VC-17")]
    public async Task Like_escape_character_matches_literals()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var userId = await SqlTestData.InsertCitizenAsync(connection, "like@example.com", TestContext.Current.CancellationToken);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                """
                INSERT INTO complaints
                  (reference, title, description, address, latitude, longitude, category_id, department_id,
                   reporter_id, reporter_fingerprint, anonymous, status, zone_code, due_at, created_at, updated_at)
                VALUES
                  ('CP-2026-LIKEESCAPE01', '100%_done!', 'D', 'A', 1, 1, 1, 1,
                   @user, @fp, 0, 'REPORTED', 'Z', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6))
                """;
            SqlTestData.Add(command, "@user", userId);
            SqlTestData.Add(command, "@fp", SqlTestData.Fingerprint);
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        var pattern = LikePattern.Contains("100%_done!");
        var hits = await db.Complaints.AsNoTracking()
            .Where(c => EF.Functions.Like(c.Title, pattern, "!"))
            .CountAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, hits);

        var wild = await db.Complaints.AsNoTracking()
            .Where(c => EF.Functions.Like(c.Title, LikePattern.Contains("100%"), "!"))
            .CountAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, wild);
    }

    private static async Task<(long UserId, long ComplaintId)> SeedAsync(
        System.Data.Common.DbConnection connection,
        string email,
        string reference)
    {
        var user = await SqlTestData.InsertCitizenAsync(connection, email);
        var complaint = await SqlTestData.InsertComplaintAsync(connection, user, reference);
        return (user, complaint);
    }

    private static async Task RoundTripBlobAsync(
        System.Data.Common.DbConnection connection,
        long complaintId,
        int size)
    {
        var bytes = new byte[size];
        Random.Shared.NextBytes(bytes);

        await using var insertEvidence = connection.CreateCommand();
        insertEvidence.CommandText =
            """
            INSERT INTO complaint_evidence
              (complaint_id, purpose, content_type, byte_size, width, height, created_at)
            VALUES
              (@c, 'ORIGINAL', 'image/jpeg', @size, 10, 10, UTC_TIMESTAMP(6));
            SELECT LAST_INSERT_ID();
            """;
        SqlTestData.Add(insertEvidence, "@c", complaintId);
        SqlTestData.Add(insertEvidence, "@size", size);
        var evidenceId = Convert.ToInt64(
            await insertEvidence.ExecuteScalarAsync(),
            CultureInfo.InvariantCulture);

        await using var insertContent = connection.CreateCommand();
        insertContent.CommandText = "INSERT INTO evidence_content (evidence_id, content) VALUES (@id, @bytes)";
        SqlTestData.Add(insertContent, "@id", evidenceId);
        SqlTestData.Add(insertContent, "@bytes", bytes);
        await insertContent.ExecuteNonQueryAsync();

        await using var read = connection.CreateCommand();
        read.CommandText = "SELECT content FROM evidence_content WHERE evidence_id = @id";
        SqlTestData.Add(read, "@id", evidenceId);
        var loaded = (byte[])(await read.ExecuteScalarAsync())!;
        Assert.Equal(bytes.Length, loaded.Length);
        Assert.Equal(bytes[0], loaded[0]);
        Assert.Equal(bytes[^1], loaded[^1]);
    }
}
