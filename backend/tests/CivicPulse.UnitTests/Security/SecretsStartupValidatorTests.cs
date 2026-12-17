using System.Text;
using CivicPulse.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CivicPulse.UnitTests.Security;

public sealed class SecretsStartupValidatorTests
{
    [Fact]
    [Trait("Req", "IMP-068")]
    [Trait("Req", "BR-ANO-08")]
    public void StrongDistinctKeys_Pass()
    {
        var config = Build(
            Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray()),
            Convert.ToBase64String(Enumerable.Range(33, 32).Select(i => (byte)i).ToArray()));

        Assert.Empty(SecretsStartupValidator.CollectProblems(config));
        SecretsStartupValidator.Validate(config, NullLogger.Instance);
    }

    [Theory]
    [Trait("Req", "IMP-068")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankKey_Fails(string? value)
    {
        var good = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
        var config = Build(value, good);
        var problems = SecretsStartupValidator.CollectProblems(config);
        Assert.Contains(problems, p => p.Contains("Security:FingerprintKey", StringComparison.Ordinal));
        Assert.All(problems, p => Assert.DoesNotContain("AQID", p, StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "IMP-068")]
    public void InvalidBase64_Fails()
    {
        var good = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
        var problems = SecretsStartupValidator.CollectProblems(Build("not-base64!!!", good));
        Assert.NotEmpty(problems);
    }

    [Fact]
    [Trait("Req", "IMP-068")]
    public void ShortDecoded_Fails()
    {
        var good = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
        var shortKey = Convert.ToBase64String(new byte[31]);
        Assert.NotEmpty(SecretsStartupValidator.CollectProblems(Build(shortKey, good)));
    }

    [Fact]
    [Trait("Req", "IMP-068")]
    public void LowEntropy_Fails()
    {
        var good = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
        var low = Convert.ToBase64String(Enumerable.Repeat((byte)7, 32).ToArray());
        Assert.NotEmpty(SecretsStartupValidator.CollectProblems(Build(low, good)));
    }

    [Fact]
    [Trait("Req", "IMP-068")]
    public void PlaceholderPrintable_Fails()
    {
        var good = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
        var placeholder = Convert.ToBase64String(Encoding.ASCII.GetBytes("changeme-changeme-changeme-changeme!!"));
        Assert.NotEmpty(SecretsStartupValidator.CollectProblems(Build(placeholder, good)));
    }

    [Fact]
    [Trait("Req", "IMP-068")]
    public void EqualKeys_Fail()
    {
        var key = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
        var problems = SecretsStartupValidator.CollectProblems(Build(key, key));
        Assert.True(problems.Count >= 2);
    }

    [Fact]
    [Trait("Req", "IMP-068")]
    public void Validate_ThrowsAfterCriticalPath()
    {
        var config = Build(string.Empty, string.Empty);
        Assert.Throws<InvalidOperationException>(
            () => SecretsStartupValidator.Validate(config, NullLogger.Instance));
    }

    private static IConfiguration Build(string? fingerprint, string? session) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Security:FingerprintKey"] = fingerprint,
                    ["Security:SessionSigningKey"] = session,
                })
            .Build();
}
