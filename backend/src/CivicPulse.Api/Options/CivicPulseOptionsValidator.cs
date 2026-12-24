using CivicPulse.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace CivicPulse.Api.Options;

/// <summary>
/// Non-secret option rules that can run at start without user-secrets filled (TRD 24.2).
/// Full secret refusal is SecretsStartupValidator (later phase).
/// </summary>
public sealed class CivicPulseOptionsValidator :
    IValidateOptions<SecurityOptions>,
    IValidateOptions<DemoOptions>
{
    private readonly IHostEnvironment _environment;

    public CivicPulseOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string? name, SecurityOptions options)
    {
        if (options.SessionMinutes is < 1 or > 480)
        {
            return ValidateOptionsResult.Fail("Security:SessionMinutes must be between 1 and 480.");
        }

        var isDevOrTest = _environment.IsDevelopment()
            || string.Equals(_environment.EnvironmentName, "Testing", StringComparison.OrdinalIgnoreCase);

        if (options.SessionMinutes != 30 && !isDevOrTest)
        {
            return ValidateOptionsResult.Fail(
                "Security:SessionMinutes may differ from 30 only in Development or Testing.");
        }

        if (!options.CookieSecure && !isDevOrTest)
        {
            return ValidateOptionsResult.Fail(
                "Security:CookieSecure may be false only in Development or Testing.");
        }

        return ValidateOptionsResult.Success;
    }

    public ValidateOptionsResult Validate(string? name, DemoOptions options)
    {
        if (options.Enabled && !_environment.IsDevelopment())
        {
            return ValidateOptionsResult.Fail("Demo:Enabled may be true only in Development.");
        }

        return ValidateOptionsResult.Success;
    }
}
