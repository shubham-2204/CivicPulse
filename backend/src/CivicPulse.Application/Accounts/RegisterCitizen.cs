using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Application.Validation;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

public sealed class RegisterCitizen
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;

    public RegisterCitizen(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
    }

    public async Task ExecuteAsync(
        string? displayName,
        string? email,
        string? password,
        string? passwordConfirmation,
        bool callerIsAuthenticated,
        CancellationToken cancellationToken = default)
    {
        if (callerIsAuthenticated)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var errors = RegisterCitizenValidator.Validate(displayName, email, password, passwordConfirmation);
        if (errors.Count > 0)
        {
            throw new ValidationException(ErrorCodes.ValidationFailed, errors);
        }

        var normalizedEmail = RegisterCitizenValidator.NormalizeEmail(email!);
        var exists = await _db.Users.AsNoTracking()
            .AnyAsync(user => user.Email == normalizedEmail, cancellationToken);
        if (exists)
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]>
                {
                    ["email"] = [RegisterCitizenValidator.EmailAlreadyRegistered],
                });
        }

        var user = User.CreateCitizen(
            normalizedEmail,
            _passwordHasher.Hash(password!),
            displayName!.Trim(),
            _timeProvider.GetUtcNow().UtcDateTime);

        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (LooksLikeDuplicateKey(exception))
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]>
                {
                    ["email"] = [RegisterCitizenValidator.EmailAlreadyRegistered],
                });
        }
    }

    private static bool LooksLikeDuplicateKey(DbUpdateException exception)
    {
        for (var current = (Exception?)exception; current is not null; current = current.InnerException)
        {
            var text = current.Message;
            if (text.Contains("1062", StringComparison.Ordinal)
                || text.Contains("Duplicate", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
