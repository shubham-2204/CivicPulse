using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Persistence;

[Collection("civicpulse-db")]
public sealed class CivicPulseDbContextTests
{
    private readonly DatabaseFixture _fixture;

    public CivicPulseDbContextTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-051")]
    [Trait("Req", "TD-17")]
    public async Task Opens_against_civicpulse_test_with_utc_session_and_utf8mb4()
    {
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();

        Assert.True(await db.Database.CanConnectAsync(TestContext.Current.CancellationToken));

        // Open through EF so SessionTimeZoneInterceptor runs (direct ADO Open bypasses it).
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT @@session.time_zone, @@character_set_connection, DATABASE()";
            await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);

            Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
            Assert.Equal("+00:00", reader.GetString(0));
            Assert.Equal("utf8mb4", reader.GetString(1));
            Assert.Equal("civicpulse_test", reader.GetString(2));
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
