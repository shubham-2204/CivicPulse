using System.Net;
using System.Text.Json;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Security;
using CivicPulse.Infrastructure.Seeding;
using CivicPulse.IntegrationTests.Officer;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Insights;

[Collection("civicpulse-db")]
public sealed class DemoSeedTests
{
    private readonly DatabaseFixture _fixture;

    public DemoSeedTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-164")]
    [Trait("Req", "F-OPS-01")]
    public async Task Disabled_demo_mode_creates_no_demo_accounts_and_hides_the_session_block()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var visitor = factory.CreateClient(new() { HandleCookies = true });

        using var session = await visitor.GetAsync(
            "/api/v1/session", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        using var doc = JsonDocument.Parse(
            await session.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal(JsonValueKind.Null, doc.RootElement.GetProperty("demo").ValueKind);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        Assert.False(
            await db.Users.AnyAsync(
                user => user.Email == SeedDemoData.CitizenEmail
                    || user.Email == SeedDemoData.OfficerEmail
                    || user.Email == SeedDemoData.AdministratorEmail,
                TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.Complaints.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    [Trait("Req", "IMP-164")]
    [Trait("Req", "FR-OPS-01")]
    public async Task Seed_creates_every_status_overdue_anonymity_and_is_idempotent()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var factory = _fixture.CreateApiFactory();
        using var citizen = factory.CreateClient(new() { HandleCookies = true });

        await SeedDemoData.RunAsync(factory.Services, TestContext.Current.CancellationToken);
        await SeedDemoData.RunAsync(factory.Services, TestContext.Current.CancellationToken);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        Assert.Equal(
            1,
            await db.Users.CountAsync(
                user => user.Email == SeedDemoData.CitizenEmail,
                TestContext.Current.CancellationToken));
        Assert.True(
            await db.Users.AnyAsync(
                user => user.Email == AnonymousAccount.Email,
                TestContext.Current.CancellationToken));
        Assert.Equal(
            SeedDemoData.ComplaintCount,
            await db.Complaints.CountAsync(TestContext.Current.CancellationToken));

        var statuses = await db.Complaints
            .Select(c => c.Status)
            .Distinct()
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Contains(ComplaintStatus.Reported, statuses);
        Assert.Contains(ComplaintStatus.Assigned, statuses);
        Assert.Contains(ComplaintStatus.InProgress, statuses);
        Assert.Contains(ComplaintStatus.Resolved, statuses);
        Assert.Contains(ComplaintStatus.Closed, statuses);
        Assert.Contains(ComplaintStatus.Rejected, statuses);

        var now = factory.TimeProvider.GetUtcNow().UtcDateTime;
        var overdue = await db.Complaints.CountAsync(
            c => (c.Status == ComplaintStatus.Reported
                    || c.Status == ComplaintStatus.Assigned
                    || c.Status == ComplaintStatus.InProgress)
                && c.DueAt < now,
            TestContext.Current.CancellationToken);
        Assert.True(overdue > 0);
        Assert.True(
            await db.Complaints.AnyAsync(c => c.Anonymous, TestContext.Current.CancellationToken));
        Assert.True(
            await db.ComplaintEvidence.AnyAsync(TestContext.Current.CancellationToken));

        await OfficerTestSupport.SignInAsync(
            citizen, SeedDemoData.CitizenEmail, DemoCredentials.Password);
        using var mine = await citizen.GetAsync(
            "/api/v1/me/complaints", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
    }
}
