using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CivicPulse.Infrastructure.Security;

/// <summary>TRD §10.5 / §30.4 step 4: provision the initial administrator from configuration.</summary>
public static class BootstrapAdministrator
{
    private static readonly Action<ILogger, string, Exception?> _logCritical =
        LoggerMessage.Define<string>(
            LogLevel.Critical,
            new EventId(1, nameof(BootstrapAdministrator)),
            "Administrator bootstrap failed: {Message}");

    private static readonly Action<ILogger, Exception?> _logCreated =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(2, nameof(BootstrapAdministrator)),
            "Bootstrap administrator account created.");

    private static readonly Action<ILogger, Exception?> _logUnchanged =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(3, nameof(BootstrapAdministrator)),
            "Bootstrap administrator already present; password left unchanged.");

    public static async Task RunAsync(
        IServiceProvider services,
        IConfiguration configuration,
        TimeProvider timeProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(timeProvider);

        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        var displayName = configuration["Admin:DisplayName"];

        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        // Shape already validated in RemainingOptionsStartupValidator.
        var normalizedEmail = email!.Trim().ToLowerInvariant();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("CivicPulse.Startup");

        try
        {
            await using var scope = services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<CivicPulseDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var existing = await db.Users
                .SingleOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

            if (existing is not null)
            {
                if (existing.Role != UserRole.Administrator)
                {
                    Fail(logger, "Configuration setting 'Admin:Email' belongs to a non-administrator.");
                }

                _logUnchanged(logger, null);
                return;
            }

            var hash = hasher.Hash(password!);
            var user = User.CreateAdministrator(
                normalizedEmail,
                hash,
                displayName ?? string.Empty,
                timeProvider.GetUtcNow().UtcDateTime);

            db.Users.Add(user);
            await db.SaveChangesAsync(cancellationToken);
            _logCreated(logger, null);
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            Fail(logger, "Administrator bootstrap failed.", exception);
        }
    }

    private static void Fail(ILogger logger, string message, Exception? exception = null)
    {
        _logCritical(logger, message, exception);
        throw new InvalidOperationException(message, exception);
    }
}
