using CivicPulse.Application.Security;

namespace CivicPulse.UnitTests.Security;

public sealed class SafePathTests
{
    [Theory]
    [Trait("Req", "IMP-077")]
    [Trait("Req", "NFR-SEC-12")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("/community", "/community")]
    [InlineData("//evil", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("/ok\\x", "/")]
    [InlineData("relative", "/")]
    public void Resolve_GuardsHostilePaths(string? input, string expected)
    {
        Assert.Equal(expected, SafePath.Resolve(input));
    }
}
