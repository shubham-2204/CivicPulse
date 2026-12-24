using CivicPulse.Infrastructure.Configuration;

namespace CivicPulse.UnitTests.Api;

public sealed class OptionsValidatorTests
{
    [Fact]
    [Trait("Req", "TRD-24.2")]
    public void Security_DefaultSessionMinutes_Succeeds()
    {
        var validator = new OptionsStartupValidator("Production");
        var result = validator.Validate(null, new SecurityOptions { SessionMinutes = 30, CookieSecure = true });
        Assert.True(result.Succeeded);
    }

    [Fact]
    [Trait("Req", "TD-44")]
    public void Security_NonDefaultSessionMinutes_FailsOutsideDev()
    {
        var validator = new OptionsStartupValidator("Production");
        var result = validator.Validate(null, new SecurityOptions { SessionMinutes = 60, CookieSecure = true });
        Assert.True(result.Failed);
    }

    [Fact]
    [Trait("Req", "TD-41")]
    public void Security_CookieSecureFalse_FailsOutsideDevelopment()
    {
        var validator = new OptionsStartupValidator("Production");
        var result = validator.Validate(null, new SecurityOptions { SessionMinutes = 30, CookieSecure = false });
        Assert.True(result.Failed);
    }

    [Fact]
    [Trait("Req", "TRD-24.2")]
    public void SecurityOptions_ToString_HidesSecrets()
    {
        var options = new SecurityOptions
        {
            SessionSigningKey = "super-secret-key",
            FingerprintKey = "another-secret",
        };

        Assert.Equal(nameof(SecurityOptions), options.ToString());
        Assert.DoesNotContain("super-secret", options.ToString(), StringComparison.Ordinal);
    }
}
