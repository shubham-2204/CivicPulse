using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using CivicPulse.Application.Insights;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using MySql.Data.MySqlClient;

namespace CivicPulse.IntegrationTests.Insights;

[Collection("civicpulse-db")]
public sealed class CsvExportTests
{
    private readonly DatabaseFixture _fixture;

    public CsvExportTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-155")]
    [Trait("Req", "API-41")]
    [Trait("Req", "PERM-40")]
    public async Task Export_requires_sign_in_and_returns_csv_headers()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var visitor = factory.CreateClient();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });

        using (var anonymous = await visitor.GetAsync(
                   "/api/v1/exports/complaints.csv", TestContext.Current.CancellationToken))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        }

        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "csv-citizen@example.com");
        _ = await OfficerTestSupport.SubmitAsync(citizen, "Own export csv title");

        using var export = await citizen.GetAsync(
            "/api/v1/exports/complaints.csv", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("text/csv; charset=utf-8", export.Content.Headers.ContentType?.ToString());
        Assert.Equal("no-store", export.Headers.CacheControl?.ToString());
        Assert.Contains(
            "civicpulse-reports.csv",
            export.Content.Headers.ContentDisposition?.ToString() ?? string.Empty,
            StringComparison.Ordinal);

        var bytes = await export.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0xEF, bytes[0]);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("\r\n", text, StringComparison.Ordinal);
        var rows = ParseCsv(text);
        Assert.Equal(
            [
                "Reference",
                "Title",
                "Category",
                "Department",
                "Status",
                "Zone",
                "Address",
                "Latitude",
                "Longitude",
                "Created UTC",
                "Updated UTC",
                "Due UTC",
                "Overdue (Yes/No)",
                "Anonymous (Yes/No)",
            ],
            rows[0]);
        Assert.True(rows.Count >= 2);
        AssertNoIdentity(text, "csv-citizen@example.com");
    }

    [Fact]
    [Trait("Req", "IMP-155")]
    [Trait("Req", "EC-49")]
    [Trait("Req", "BR-INS-01")]
    public async Task Export_is_role_scoped_and_capped_at_1000_newest_rows()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });
        using var other = factory.CreateClient(new() { HandleCookies = true });
        using var officer = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        var officerId = await OfficerTestSupport.CreateOfficerAsync(
            admin, "Csv Officer", "csv-officer@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "csv-scope-citizen@example.com");
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(other, "csv-scope-other@example.com");
        await OfficerTestSupport.SignInAsync(
            officer, "csv-officer@example.com", OfficerTestSupport.OfficerPassword);

        var ownId = await OfficerTestSupport.SubmitAsync(citizen, "Own scoped csv title");
        var otherId = await OfficerTestSupport.SubmitAsync(other, "Other scoped csv title");
        await OfficerTestSupport.AssignAsync(admin, ownId, officerId);

        var ownRef = await ReadReferenceAsync(citizen, ownId);
        var otherRef = await ReadReferenceAsync(other, otherId);

        var citizenRows = await ReadExportAsync(citizen, string.Empty);
        Assert.Contains(citizenRows, row => row[0] == ownRef);
        Assert.DoesNotContain(citizenRows, row => row[0] == otherRef);

        var officerRows = await ReadExportAsync(officer, string.Empty);
        Assert.Contains(officerRows, row => row[0] == ownRef);
        Assert.DoesNotContain(officerRows, row => row[0] == otherRef);

        var adminRows = await ReadExportAsync(admin, string.Empty);
        Assert.Contains(adminRows, row => row[0] == ownRef);
        Assert.Contains(adminRows, row => row[0] == otherRef);

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            var reporter = await UserIdAsync(connection, "csv-scope-citizen@example.com");
            for (var i = 0; i < 1001; i++)
            {
                _ = await SqlTestData.InsertComplaintAsync(
                    connection,
                    reporter,
                    $"CP-CAP-{i:0000}",
                    cancellationToken: TestContext.Current.CancellationToken);
            }

            _ = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CAP-DELETED",
                deleted: true,
                cancellationToken: TestContext.Current.CancellationToken);
        }

        var capped = await ReadExportAsync(citizen, string.Empty);
        Assert.Equal(ExportComplaintsCsv.MaxRows, capped.Count - 1);
        Assert.DoesNotContain(capped, row => row[0] == "CP-CAP-DELETED");
    }

    [Fact]
    [Trait("Req", "IMP-155")]
    [Trait("Req", "EC-50")]
    [Trait("Req", "BR-INS-04")]
    [Trait("Req", "BR-INS-06")]
    public async Task Export_applies_filters_formula_protection_and_hostile_text()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var admin = factory.CreateClient(new() { HandleCookies = true });
        using var citizen = factory.CreateClient(new() { HandleCookies = true });

        await OfficerTestSupport.SeedAdministratorAsync(factory);
        await OfficerTestSupport.SignInAsync(
            admin, OfficerTestSupport.AdminEmail, OfficerTestSupport.AdminPassword);
        await OfficerTestSupport.RegisterAndSignInCitizenAsync(citizen, "csv-filter@example.com");

        var keepId = await OfficerTestSupport.SubmitAsync(citizen, "Keep filter csv title");
        var dropId = await OfficerTestSupport.SubmitAsync(citizen, "Drop other csv title");
        var keepRef = await ReadReferenceAsync(citizen, keepId);
        var dropRef = await ReadReferenceAsync(citizen, dropId);

        using (var list = await citizen.GetAsync(
                   "/api/v1/me/complaints?status=REPORTED&q=Keep&page=0",
                   TestContext.Current.CancellationToken))
        {
            using var listDoc = JsonDocument.Parse(
                await list.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var listRefs = listDoc.RootElement.GetProperty("page").GetProperty("items")
                .EnumerateArray()
                .Select(item => item.GetProperty("reference").GetString())
                .ToArray();
            var csvRows = await ReadExportAsync(citizen, "?status=REPORTED&q=Keep");
            var csvRefs = csvRows.Skip(1).Select(row => row[0]).ToArray();
            Assert.Equal(listRefs, csvRefs);
            Assert.Contains(keepRef, csvRefs);
            Assert.DoesNotContain(dropRef, csvRefs);
        }

        await using (var connection = new MySqlConnection(_fixture.ConnectionString))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, keepId, "=cmd|' /C calc'!A0");
            var reporter = await UserIdAsync(connection, "csv-filter@example.com");
            var quotedId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-QUOTE1",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, quotedId, "say \"hi\", there");
            var hindiId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-HINDI1",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, hindiId, "सड़क");
            var plusId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-PLUS1",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, plusId, "+1");
            var minusId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-MINUS",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, minusId, "-1");
            var atId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-ATSUM",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, atId, "@SUM(1)");
            var spaceId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-SPACE",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, spaceId, "   =hidden");
            var tabId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-TAB01",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, tabId, "\tTAB");
            var crId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-CR001",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, crId, "\rCR");
            var lfId = await SqlTestData.InsertComplaintAsync(
                connection,
                reporter,
                "CP-CSV-LF001",
                cancellationToken: TestContext.Current.CancellationToken);
            await SetTitleAsync(connection, lfId, "\nLF");
        }

        var hostile = await ReadExportAsync(admin, string.Empty);
        Assert.Contains(hostile, row => row[1] == "'=cmd|' /C calc'!A0");
        Assert.Contains(hostile, row => row[1] == "'+1");
        Assert.Contains(hostile, row => row[1] == "'-1");
        Assert.Contains(hostile, row => row[1] == "'@SUM(1)");
        Assert.Contains(hostile, row => row[1] == "'   =hidden");
        Assert.Contains(hostile, row => row[1] == "'\tTAB");
        Assert.Contains(hostile, row => row[1] == "'\rCR");
        Assert.Contains(hostile, row => row[1] == "'\nLF");
        Assert.Contains(hostile, row => row[1] == "say \"hi\", there");
        Assert.Contains(hostile, row => row[1] == "सड़क");

        using (var badStatus = await citizen.GetAsync(
                   "/api/v1/exports/complaints.csv?status=NOPE",
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                badStatus, HttpStatusCode.BadRequest, "STATUS_FILTER_INVALID");
        }

        using (var badCategory = await admin.GetAsync(
                   "/api/v1/exports/complaints.csv?categoryId=99999",
                   TestContext.Current.CancellationToken))
        {
            await OfficerTestSupport.AssertProblemAsync(
                badCategory, HttpStatusCode.BadRequest, "CATEGORY_INVALID");
        }

        using var adminCategory = await admin.GetAsync(
            "/api/v1/exports/complaints.csv?categoryId=1",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, adminCategory.StatusCode);

        using var citizenCategory = await citizen.GetAsync(
            "/api/v1/exports/complaints.csv?categoryId=99999",
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, citizenCategory.StatusCode);
    }

    private static async Task<List<string[]>> ReadExportAsync(HttpClient client, string query)
    {
        using var export = await client.GetAsync(
            "/api/v1/exports/complaints.csv" + query, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        var bytes = await export.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        return ParseCsv(text);
    }

    private static List<string[]> ParseCsv(string text)
    {
        var rows = new List<string[]>();
        var cells = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    current.Append(ch);
                }

                continue;
            }

            if (ch == '"')
            {
                quoted = true;
            }
            else if (ch == ',')
            {
                cells.Add(current.ToString());
                current.Clear();
            }
            else if (ch == '\r')
            {
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }

                cells.Add(current.ToString());
                current.Clear();
                rows.Add(cells.ToArray());
                cells.Clear();
            }
            else if (ch != '\n')
            {
                current.Append(ch);
            }
        }

        if (current.Length > 0 || cells.Count > 0)
        {
            cells.Add(current.ToString());
            rows.Add(cells.ToArray());
        }

        return rows;
    }

    private static void AssertNoIdentity(string csv, string email)
    {
        Assert.DoesNotContain(email, csv, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("fingerprint", csv, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Description text for test", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("Large pothole causing traffic delay here", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("displayName", csv, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phone", csv, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> ReadReferenceAsync(HttpClient client, long id)
    {
        using var detail = await client.GetAsync(
            $"/api/v1/complaints/{id}", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(
            await detail.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return doc.RootElement.GetProperty("reference").GetString()!;
    }

    private static async Task<long> UserIdAsync(MySqlConnection connection, string email)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id FROM users WHERE email = @email";
        SqlTestData.Add(command, "@email", email);
        var id = await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
        return Convert.ToInt64(id, CultureInfo.InvariantCulture);
    }

    private static async Task SetTitleAsync(MySqlConnection connection, long id, string title)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE complaints SET title = @title WHERE id = @id";
        SqlTestData.Add(command, "@title", title);
        SqlTestData.Add(command, "@id", id);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
