using CivicPulse.Application.Validation;

namespace CivicPulse.UnitTests.Validation;

public sealed class ProfileValidatorTests
{
    private static readonly DateOnly _today = new(2026, 12, 17);

    [Fact]
    [Trait("Req", "IMP-118")]
    public void Accepts_minimal_valid_profile()
    {
        var errors = ProfileValidator.Validate(
            "Ada Lovelace",
            null,
            null,
            null,
            null,
            null,
            null,
            "en",
            "system",
            null,
            null,
            _today);
        Assert.Empty(errors);
    }

    [Fact]
    [Trait("Req", "IMP-118")]
    public void Rejects_future_dob_and_half_home_pair()
    {
        var errors = ProfileValidator.Validate(
            "Ada",
            _today,
            null,
            null,
            null,
            null,
            null,
            "en",
            "light",
            26.9,
            null,
            _today);
        Assert.Equal("DATE_NOT_IN_PAST", errors["dateOfBirth"][0]);
        Assert.Equal("HOME_LOCATION_PAIR", errors["homeLatitude"][0]);
    }

    [Fact]
    [Trait("Req", "IMP-118")]
    public void Rejects_invalid_phone_and_language()
    {
        var errors = ProfileValidator.Validate(
            "Ada",
            null,
            "abc",
            null,
            null,
            null,
            null,
            "fr",
            "neon",
            null,
            null,
            _today);
        Assert.Equal("INVALID_PHONE", errors["phone"][0]);
        Assert.Equal("INVALID_LANGUAGE", errors["language"][0]);
        Assert.Equal("INVALID_THEME", errors["theme"][0]);
    }
}
