using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.Infrastructure.Security;
using CivicPulse.Infrastructure.Seeding;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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

        var admin = new AdminOptions
        {
            Email = "bootstrap-admin@example.com",
            Password = "BootstrapPass12",
            DisplayName = "City Admin",
        };

        await using var provider = CreateProvider();
        var time = new FakeTimeProvider(DateTimeOffset.UtcNow);

        await BootstrapAdministrator.RunAsync(provider, admin, time, TestContext.Current.CancellationToken);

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

        var adminChanged = new AdminOptions
        {
            Email = "bootstrap-admin@example.com",
            Password = "DifferentPass99",
            DisplayName = "Other Name",
        };

        await BootstrapAdministrator.RunAsync(provider, adminChanged, time, TestContext.Current.CancellationToken);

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

        var admin = new AdminOptions
        {
            Email = "citizen-taken@example.com",
            Password = "BootstrapPass12",
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            BootstrapAdministrator.RunAsync(
                provider,
                admin,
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
        await BootstrapAdministrator.RunAsync(
            provider,
            new AdminOptions(),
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
            .AddSingleton<IOptions<SecurityOptions>>(Options.Create(new SecurityOptions
            {
                FingerprintKey = Convert.ToBase64String(new byte[32]),
                SessionSigningKey = Convert.ToBase64String(Enumerable.Repeat((byte)9, 32).ToArray()),
            }))
            .BuildServiceProvider();
}
