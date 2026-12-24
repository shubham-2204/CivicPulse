using CivicPulse.Application.Persistence;
using CivicPulse.Application.Validation;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

/// <summary>API-12 update own profile (TRD §9.5).</summary>
public sealed class UpdateProfile
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _timeProvider;

    public UpdateProfile(IApplicationDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<ProfileResult> ExecuteAsync(
        long userId,
        UpdateProfileCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var errors = ProfileValidator.Validate(
            command.DisplayName,
            command.DateOfBirth,
            command.Phone,
            command.Address,
            command.City,
            command.PostalCode,
            command.Neighbourhood,
            command.Language,
            command.Theme,
            command.HomeLatitude,
            command.HomeLongitude,
            today);
        if (errors.Count > 0)
        {
            throw new ValidationException(ErrorCodes.ValidationFailed, errors);
        }

        var user = await _db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.ReportNotFound);

        user.UpdateProfile(
            new ProfileDetails(
                command.DisplayName!,
                command.DateOfBirth,
                command.Phone,
                command.Address,
                command.City,
                command.PostalCode,
                command.Neighbourhood,
                LanguageLiteral.FromLiteral(command.Language!),
                ThemePreferenceLiteral.FromLiteral(command.Theme!),
                command.HomeLatitude,
                command.HomeLongitude),
            now);

        await _db.SaveChangesAsync(cancellationToken);
        return ProfileResult.From(user);
    }
}

public sealed class UpdateProfileCommand
{
    public string? DisplayName { get; init; }

    public DateOnly? DateOfBirth { get; init; }

    public string? Phone { get; init; }

    public string? Address { get; init; }

    public string? City { get; init; }

    public string? PostalCode { get; init; }

    public string? Neighbourhood { get; init; }

    public string? Language { get; init; }

    public string? Theme { get; init; }

    public double? HomeLatitude { get; init; }

    public double? HomeLongitude { get; init; }
}
