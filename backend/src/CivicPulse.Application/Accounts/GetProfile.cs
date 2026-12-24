using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Accounts;

/// <summary>API-11 own profile (TRD §9.5).</summary>
public sealed class GetProfile
{
    private readonly IApplicationDbContext _db;

    public GetProfile(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ProfileResult> ExecuteAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.ReportNotFound);

        return ProfileResult.From(user);
    }
}

public sealed record ProfileResult(
    string DisplayName,
    string Email,
    string Role,
    DateTime MemberSince,
    DateOnly? DateOfBirth,
    string? Phone,
    string? Address,
    string? City,
    string? PostalCode,
    string? Neighbourhood,
    double? HomeLatitude,
    double? HomeLongitude,
    string Language,
    string Theme)
{
    public static ProfileResult From(Domain.Entities.User user) =>
        new(
            user.DisplayName,
            user.Email,
            UserRoleLiteral.ToLiteral(user.Role),
            user.CreatedAt,
            user.DateOfBirth,
            user.Phone,
            user.Address,
            user.City,
            user.PostalCode,
            user.Neighbourhood,
            user.HomeLatitude,
            user.HomeLongitude,
            LanguageLiteral.ToLiteral(user.Language),
            ThemePreferenceLiteral.ToLiteral(user.Theme));
}
