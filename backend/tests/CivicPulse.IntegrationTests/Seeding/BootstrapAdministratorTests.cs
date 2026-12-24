using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.Infrastructure.Security;
using CivicPulse.Infrastructure.Seeding;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.IntegrationTests.Seeding;

[Collection("civicpulse-db")]
public sealed class BootstrapAdministratorTests
{
    private readonly DatabaseFixture _fixture;

    public BootstrapAdministratorTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait("Req", "IMP-083")]
    public async Task CreatesAdministrator_AndSecondRunDoesNotOverwritePassword()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);

        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Admin:Email"] = "bootstrap-admin@example.com",
                ["Admin:Password"] = "BootstrapPass12",
                ["Admin:DisplayName"] = "City Admin",
                ["Security:FingerprintKey"] = Convert.ToBase64String(new byte[32]),
            }).Build();

        await using var provider = CreateProvider();
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);

        await BootstrapAdministrator.RunAsync(provider, config, time, TestContext.Current.CancellationToken);

        string firstHash;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var user = await db.Users.SingleAsync(
                u => u.Email == "bootstrap-admin@example.com",
                TestContext.Current.CancellationToken);
            Assert.Equal(UserRole.Administrator, user.Role);
            Assert.Equal("City Admin", user.DisplayName);
            Assert.True(user.Enabled);
            firstHash = user.PasswordHash;
        }

        var configChanged = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Admin:Email"] = "bootstrap-admin@example.com",
                ["Admin:Password"] = "DifferentPass99",
                ["Admin:DisplayName"] = "Other Name",
                ["Security:FingerprintKey"] = Convert.ToBase64String(new byte[32]),
            }).Build();

        await BootstrapAdministrator.RunAsync(provider, configChanged, time, TestContext.Current.CancellationToken);

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var user = await db.Users.SingleAsync(
                u => u.Email == "bootstrap-admin@example.com",
                TestContext.Current.CancellationToken);
            Assert.Equal(firstHash, user.PasswordHash);
            Assert.Equal("City Admin", user.DisplayName);
        }
    }

    [Fact]
    [Trait("Req", "IMP-083")]
    public async Task EmailOfNonAdministrator_Refuses()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = CreateProvider();

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            db.Users.Add(User.CreateCitizen(
                "citizen-taken@example.com",
                hasher.Hash("password12"),
                "Citizen",
                DateTime.UtcNow));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Admin:Email"] = "citizen-taken@example.com",
                ["Admin:Password"] = "BootstrapPass12",
            }).Build();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            BootstrapAdministrator.RunAsync(
                provider,
                config,
                _fixture.TimeProvider,
                TestContext.Current.CancellationToken));
        Assert.Contains("non-administrator", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("BootstrapPass12", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "IMP-083")]
    public async Task NeitherEmailNorPassword_StartsWithoutAdmin()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        await using var provider = CreateProvider();
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Admin:Email"] = "",
                ["Admin:Password"] = "",
            }).Build();

        await BootstrapAdministrator.RunAsync(
            provider,
            config,
            _fixture.TimeProvider,
            TestContext.Current.CancellationToken);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        Assert.Equal(0, await db.Users.CountAsync(TestContext.Current.CancellationToken));
    }

    private ServiceProvider CreateProvider() =>
        new ServiceCollection()
            .AddLogging()
            .AddSingleton<ILoggerFactory>(_ => NullLoggerFactory.Instance)
            .AddCivicPulsePersistence(_fixture.ConnectionString)
            .AddCivicPulseSecurity()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Security:FingerprintKey"] = Convert.ToBase64String(new byte[32]),
                    ["Security:SessionSigningKey"] = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
                }).Build())
            .BuildServiceProvider();
}
