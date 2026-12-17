using CivicPulse.Api.Security;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CivicPulse.Api.Controllers;

/// <summary>API-11 and API-12 own profile (TRD §9.5).</summary>
[ApiController]
[Route("api/v1/profile")]
[Authorize(Policy = AuthPolicies.AnyUser)]
public sealed class ProfileController : ControllerBase
{
    private readonly GetProfile _getProfile;
    private readonly UpdateProfile _updateProfile;
    private readonly ICurrentUser _currentUser;
    private readonly CookieWriter _cookies;
    private readonly TimeProvider _timeProvider;

    public ProfileController(
        GetProfile getProfile,
        UpdateProfile updateProfile,
        ICurrentUser currentUser,
        CookieWriter cookies,
        TimeProvider timeProvider)
    {
        _getProfile = getProfile;
        _updateProfile = updateProfile;
        _currentUser = currentUser;
        _cookies = cookies;
        _timeProvider = timeProvider;
    }

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _getProfile.ExecuteAsync(_currentUser.Id, cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Put(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var result = await _updateProfile.ExecuteAsync(
            _currentUser.Id,
            new UpdateProfileCommand
            {
                DisplayName = request.DisplayName,
                DateOfBirth = request.DateOfBirth,
                Phone = request.Phone,
                Address = request.Address,
                City = request.City,
                PostalCode = request.PostalCode,
                Neighbourhood = request.Neighbourhood,
                Language = request.Language,
                Theme = request.Theme,
                HomeLatitude = request.HomeLatitude,
                HomeLongitude = request.HomeLongitude,
            },
            cancellationToken);

        _cookies.SetLanguage(Response, result.Language, _timeProvider);
        _cookies.SetTheme(Response, result.Theme, _timeProvider);
        return Ok(result);
    }

    public sealed class UpdateProfileRequest
    {
        public string? DisplayName { get; set; }

        public DateOnly? DateOfBirth { get; set; }

        public string? Phone { get; set; }

        public string? Address { get; set; }

        public string? City { get; set; }

        public string? PostalCode { get; set; }

        public string? Neighbourhood { get; set; }

        public string? Language { get; set; }

        public string? Theme { get; set; }

        public double? HomeLatitude { get; set; }

        public double? HomeLongitude { get; set; }

        // Mass-assignment decoys — ignored if clients send them.
        public string? Email { get; set; }

        public string? Role { get; set; }

        public long? Id { get; set; }
    }
}
