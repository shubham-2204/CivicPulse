using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Application.Validation;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Administration;

/// <summary>API-43 create officer (TRD §9.12, §14.3).</summary>
public sealed class CreateOfficer
{
    private readonly IApplicationDbContext _db;
    private readonly ITransactionRunner _transactions;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _timeProvider;

    public CreateOfficer(
        IApplicationDbContext db,
        ITransactionRunner transactions,
        IPasswordHasher passwordHasher,
        TimeProvider timeProvider)
    {
        _db = db;
        _transactions = transactions;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
    }

    public async Task<OfficerListItem> ExecuteAsync(
        long actorUserId,
        UserRole role,
        string? displayName,
        string? email,
        string? password,
        long? departmentId,
        CancellationToken cancellationToken = default)
    {
        if (role != UserRole.Administrator)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var errors = CreateOfficerValidator.Validate(displayName, email, password);
        if (errors.Count > 0)
        {
            throw new ValidationException(ErrorCodes.ValidationFailed, errors);
        }

        if (departmentId is not long deptId)
        {
            throw new ValidationException(ErrorCodes.DepartmentInvalid);
        }

        var department = await _db.Departments.AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == deptId, cancellationToken);
        if (department is null || !department.Enabled)
        {
            throw new ValidationException(ErrorCodes.DepartmentInvalid);
        }

        var normalizedEmail = CreateOfficerValidator.NormalizeEmail(email!);
        var exists = await _db.Users.AsNoTracking()
            .AnyAsync(user => user.Email == normalizedEmail, cancellationToken);
        if (exists)
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]>
                {
                    ["email"] = [CreateOfficerValidator.EmailAlreadyRegistered],
                });
        }

        try
        {
            return await _transactions.RunAsync(
                async ct =>
                {
                    var now = _timeProvider.GetUtcNow().UtcDateTime;
                    var officer = User.CreateOfficer(
                        normalizedEmail,
                        _passwordHasher.Hash(password!),
                        displayName!.Trim(),
                        deptId,
                        now);

                    _db.Users.Add(officer);
                    await _db.SaveChangesAsync(ct);

                    _db.AdministrationEvents.Add(
                        AdministrationEvent.Create(
                            AdministrationEventCode.OfficerCreated,
                            actorUserId,
                            officer.Id,
                            now));
                    await _db.SaveChangesAsync(ct);

                    return ListOfficers.ToItem(
                        officer,
                        new Dictionary<long, Department> { [department.Id] = department });
                },
                cancellationToken);
        }
        catch (DbUpdateException exception) when (LooksLikeDuplicateKey(exception))
        {
            throw new ValidationException(
                ErrorCodes.ValidationFailed,
                new Dictionary<string, string[]>
                {
                    ["email"] = [CreateOfficerValidator.EmailAlreadyRegistered],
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
