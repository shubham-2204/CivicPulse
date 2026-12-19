using CivicPulse.Application.Validation;

namespace CivicPulse.UnitTests.Validation;

public sealed class RegisterAndOfficerValidatorTests
{
    [Fact]
    [Trait("Req", "TRD-8.4")]
    [Trait("Req", "API-03")]
    public void Register_emits_field_error_codes()
    {
        var errors = RegisterCitizenValidator.Validate("", "not-an-email", "short", "other");
        Assert.Equal("REQUIRED", errors["displayName"][0]);
        Assert.Equal("INVALID_EMAIL", errors["email"][0]);
        Assert.Equal("PASSWORD_RULE", errors["password"][0]);
        Assert.Equal("PASSWORDS_DO_NOT_MATCH", errors["passwordConfirmation"][0]);
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    [Trait("Req", "API-43")]
    public void Officer_create_emits_field_error_codes()
    {
        var empty = CreateOfficerValidator.Validate("", "bad", "short");
        Assert.Equal("REQUIRED", empty["displayName"][0]);
        Assert.Equal("INVALID_EMAIL", empty["email"][0]);

        var tooShort = CreateOfficerValidator.Validate("A", "officer@example.com", "password12");
        Assert.Equal("TOO_SHORT", tooShort["displayName"][0]);
    }
}
