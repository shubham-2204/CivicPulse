using System.Data.Common;
using System.Globalization;

namespace CivicPulse.IntegrationTests.Persistence;

/// <summary>Minimal SQL inserts for persistence verification (entities have private constructors).</summary>
internal static class SqlTestData
{
    internal const string Fingerprint =
        "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    internal static async Task<long> InsertCitizenAsync(
        DbConnection connection,
        string email,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO users
              (email, password_hash, display_name, role, enabled, department_id,
               language, theme, created_at, updated_at)
            VALUES
              (@email, '!', @name, 'CITIZEN', 1, NULL, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6));
            SELECT LAST_INSERT_ID();
            """;
        Add(command, "@email", email);
        Add(command, "@name", "Test Citizen");
        var id = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(id, CultureInfo.InvariantCulture);
    }

    internal static async Task<long> InsertOfficerAsync(
        DbConnection connection,
        string email,
        long departmentId,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO users
              (email, password_hash, display_name, role, enabled, department_id,
               language, theme, created_at, updated_at)
            VALUES
              (@email, '!', @name, 'OFFICER', 1, @dept, 'en', 'system', UTC_TIMESTAMP(6), UTC_TIMESTAMP(6));
            SELECT LAST_INSERT_ID();
            """;
        Add(command, "@email", email);
        Add(command, "@name", "Test Officer");
        Add(command, "@dept", departmentId);
        var id = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(id, CultureInfo.InvariantCulture);
    }

    internal static async Task<long> InsertComplaintAsync(
        DbConnection connection,
        long reporterId,
        string reference,
        string status = "REPORTED",
        long? officerId = null,
        double latitude = 26.9,
        double longitude = 75.8,
        long categoryId = 1,
        long departmentId = 1,
        bool deleted = false,
        string? fingerprint = null,
        string zoneCode = "ZONE_A",
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO complaints
              (reference, title, description, address, latitude, longitude,
               category_id, department_id, reporter_id, reporter_fingerprint, anonymous,
               status, assigned_officer_id, zone_code, due_at, issue_root_id,
               created_at, updated_at, resolved_at, closed_at, deleted_at)
            VALUES
              (@ref, 'Title', 'Description text for test', 'Address', @lat, @lon,
               @cat, @dept, @reporter, @fp, 0,
               @status, @officer, @zone,
               DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 1 DAY), NULL,
               UTC_TIMESTAMP(6), UTC_TIMESTAMP(6),
               IF(@status IN ('RESOLVED','CLOSED'), UTC_TIMESTAMP(6), NULL),
               IF(@status = 'CLOSED', UTC_TIMESTAMP(6), NULL),
               IF(@deleted = 1, UTC_TIMESTAMP(6), NULL));
            SELECT LAST_INSERT_ID();
            """;
        Add(command, "@ref", reference);
        Add(command, "@reporter", reporterId);
        Add(command, "@fp", fingerprint ?? Fingerprint);
        Add(command, "@status", status);
        Add(command, "@officer", officerId is null ? DBNull.Value : officerId.Value);
        Add(command, "@lat", latitude);
        Add(command, "@lon", longitude);
        Add(command, "@cat", categoryId);
        Add(command, "@dept", departmentId);
        Add(command, "@deleted", deleted ? 1 : 0);
        Add(command, "@zone", zoneCode);
        var id = await command.ExecuteScalarAsync(cancellationToken);
        var complaintId = Convert.ToInt64(id, CultureInfo.InvariantCulture);

        await using var root = connection.CreateCommand();
        root.CommandText = "UPDATE complaints SET issue_root_id = @id WHERE id = @id";
        Add(root, "@id", complaintId);
        await root.ExecuteNonQueryAsync(cancellationToken);
        return complaintId;
    }

    internal static async Task SetIssueRootAsync(
        DbConnection connection,
        long complaintId,
        long issueRootId,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE complaints SET issue_root_id = @root WHERE id = @id";
        Add(command, "@root", issueRootId);
        Add(command, "@id", complaintId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal static async Task ForceResolvedAsync(
        DbConnection connection,
        long complaintId,
        long officerId,
        CancellationToken cancellationToken = default)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE complaints
            SET status = 'RESOLVED',
                assigned_officer_id = @officer,
                resolved_at = UTC_TIMESTAMP(6),
                closed_at = NULL,
                updated_at = UTC_TIMESTAMP(6)
            WHERE id = @id
            """;
        Add(command, "@id", complaintId);
        Add(command, "@officer", officerId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal static async Task<long> InsertEvidenceAsync(
        DbConnection connection,
        long complaintId,
        string purpose,
        byte[] bytes,
        CancellationToken cancellationToken = default)
    {
        await using var meta = connection.CreateCommand();
        meta.CommandText =
            """
            INSERT INTO complaint_evidence
              (complaint_id, purpose, content_type, width, height, byte_size, created_at)
            VALUES
              (@cid, @purpose, 'image/jpeg', 8, 8, @size, UTC_TIMESTAMP(6));
            SELECT LAST_INSERT_ID();
            """;
        Add(meta, "@cid", complaintId);
        Add(meta, "@purpose", purpose);
        Add(meta, "@size", bytes.Length);
        var id = Convert.ToInt64(await meta.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);

        await using var content = connection.CreateCommand();
        content.CommandText =
            """
            INSERT INTO evidence_content (evidence_id, content)
            VALUES (@id, @bytes)
            """;
        Add(content, "@id", id);
        Add(content, "@bytes", bytes);
        await content.ExecuteNonQueryAsync(cancellationToken);
        return id;
    }

    internal static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}

