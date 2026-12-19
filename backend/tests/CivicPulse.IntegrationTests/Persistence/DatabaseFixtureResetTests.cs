using System.Globalization;
using System.Text.RegularExpressions;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class DatabaseFixtureResetTests
{
    private readonly DatabaseFixture _fixture;

    public DatabaseFixtureResetTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-063")]
    [Trait("Req", "VC-37")]
    public async Task Respawn_keeps_catalogue_and_clears_self_referencing_complaints()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        var connection = db.Database.GetDbConnection();

        var ct = TestContext.Current.CancellationToken;
        var citizen = await SqlTestData.InsertCitizenAsync(connection, "reset@example.com", ct);
        var root = await SqlTestData.InsertComplaintAsync(connection, citizen, "CP-2026-RESETROOT001", cancellationToken: ct);
        var child = await SqlTestData.InsertComplaintAsync(connection, citizen, "CP-2026-RESETCHILD01", cancellationToken: ct);
        await using (var link = connection.CreateCommand())
        {
            link.CommandText = "UPDATE complaints SET issue_root_id = @root WHERE id = @child";
            SqlTestData.Add(link, "@root", root);
            SqlTestData.Add(link, "@child", child);
            await link.ExecuteNonQueryAsync(ct);
        }

        await _fixture.ResetAsync(ct);

        Assert.Equal(9, await db.Departments.AsNoTracking().CountAsync(ct));
        Assert.Equal(16, await db.Categories.AsNoTracking().CountAsync(ct));
        Assert.Equal(0, await db.Users.AsNoTracking().CountAsync(ct));
        Assert.Equal(0, await db.Complaints.AsNoTracking().CountAsync(ct));

        await using var history = connection.CreateCommand();
        history.CommandText = "SELECT COUNT(*) FROM `__EFMigrationsHistory`";
        var count = Convert.ToInt32(await history.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
        Assert.True(count >= 1);
    }

    [Fact]
    [Trait("Req", "IMP-063")]
    public void Reset_deletes_only_from_the_test_schema()
    {
        var schemas = Regex.Matches(_fixture.ResetSql, @"DELETE FROM `(?<schema>[^`]+)`\.", RegexOptions.IgnoreCase)
            .Select(m => m.Groups["schema"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal([DatabaseFixture.TestSchema], schemas);
    }

    [Fact]
    [Trait("Req", "IMP-063")]
    public async Task Api_factory_starts_in_testing_with_fake_time_and_helpers()
    {
        await using var factory = _fixture.CreateApiFactory();
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/v1/health", TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        Assert.Same(_fixture.TimeProvider, factory.TimeProvider);
        Assert.Equal(_fixture.TimeProvider.GetUtcNow(), factory.TimeProvider.GetUtcNow());

        using var multipart = ApiTestHelpers.CreatePhotographMultipart(
            "photo",
            "shot.jpg",
            "image/jpeg",
            [0xFF, 0xD8, 0xFF, 0xD9]);
        Assert.NotNull(multipart);
    }
}
