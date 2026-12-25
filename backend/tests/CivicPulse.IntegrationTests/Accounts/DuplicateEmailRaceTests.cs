using CivicPulse.Application.Accounts;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Validation;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Persistence;
using CivicPulse.IntegrationTests.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.IntegrationTests.Accounts;

/// <summary>
/// An account with the same e-mail can be committed by another request after the existence check
/// and before the insert. The unique-key failure must still surface as the e-mail validation error.
/// </summary>
[Collection("civicpulse-db")]
public sealed class DuplicateEmailRaceTests
{
    private const string Password = "password12";

    private readonly DatabaseFixture _fixture;

    public DuplicateEmailRaceTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Register_losing_the_email_race_reports_email_already_registered()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        const string email = "race-register@example.com";
        await using var factory = _fixture.CreateApiFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var raced = InsertBeforeFirstSave(scope.ServiceProvider, email);
        var register = scope.ServiceProvider.GetRequiredService<RegisterCitizen>();

        var exception = await Assert.ThrowsAsync<ValidationException>(() => register.ExecuteAsync(
            "Race Citizen",
            email,
            Password,
            Password,
            callerIsAuthenticated: false,
            TestContext.Current.CancellationToken));

        Assert.True(raced.Inserted);
        Assert.Equal(ErrorCodes.ValidationFailed, exception.ErrorCode);
        Assert.Equal([RegisterCitizenValidator.EmailAlreadyRegistered], exception.Errors["email"]);
    }

    [Fact]
    public async Task Create_officer_losing_the_email_race_reports_email_already_registered()
    {
        await _fixture.ResetAsync(TestContext.Current.CancellationToken);
        const string email = "race-officer@example.com";
        await using var factory = _fixture.CreateApiFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var raced = InsertBeforeFirstSave(scope.ServiceProvider, email);
        var create = scope.ServiceProvider.GetRequiredService<CreateOfficer>();

        var exception = await Assert.ThrowsAsync<ValidationException>(() => create.ExecuteAsync(
            actorUserId: 1,
            UserRole.Administrator,
            "Race Officer",
            email,
            Password,
            departmentId: 1,
            TestContext.Current.CancellationToken));

        Assert.True(raced.Inserted);
        Assert.Equal(ErrorCodes.ValidationFailed, exception.ErrorCode);
        Assert.Equal([CreateOfficerValidator.EmailAlreadyRegistered], exception.Errors["email"]);
    }

    private RaceInsert InsertBeforeFirstSave(IServiceProvider services, string email)
    {
        var race = new RaceInsert();
        var context = services.GetRequiredService<CivicPulseDbContext>();
        context.SavingChanges += (_, _) =>
        {
            if (race.Inserted)
            {
                return;
            }

            race.Inserted = true;
            Task.Run(() => InsertCitizenAsync(email)).GetAwaiter().GetResult();
        };
        return race;
    }

    private async Task InsertCitizenAsync(string email)
    {
        await using var provider = _fixture.CreateProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
        await db.Database.OpenConnectionAsync(TestContext.Current.CancellationToken);
        await SqlTestData.InsertCitizenAsync(
            db.Database.GetDbConnection(), email, TestContext.Current.CancellationToken);
    }

    private sealed class RaceInsert
    {
        public bool Inserted { get; set; }
    }
}
