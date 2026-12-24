using CivicPulse.Infrastructure.Persistence;

namespace CivicPulse.UnitTests.Persistence;

public sealed class LikePatternTests
{
    [Fact]
    [Trait("Req", "BR-LST-03")]
    public void Contains_Empty_IsPercentPercent()
    {
        Assert.Equal("%%", LikePattern.Contains(string.Empty));
    }

    [Theory]
    [InlineData("!", "%!!%")]
    [InlineData("%", "%!%%")]
    [InlineData("_", "%!_%")]
    [InlineData("a%b_c!d", "%a!%b!_c!!d%")]
    [Trait("Req", "BR-LST-03")]
    public void Contains_EscapesSpecialCharacters(string input, string expected)
    {
        Assert.Equal(expected, LikePattern.Contains(input));
    }

    [Fact]
    [Trait("Req", "BR-LST-03")]
    public void Contains_TruncatesTo120Utf16Units()
    {
        var exact = new string('x', 120);
        var over = exact + "YZ";
        Assert.Equal("%" + exact + "%", LikePattern.Contains(exact));
        Assert.Equal("%" + exact + "%", LikePattern.Contains(over));
    }

    [Fact]
    [Trait("Req", "BR-LST-03")]
    public void Contains_Devanagari_Preserved()
    {
        Assert.Equal("%सड़क%", LikePattern.Contains("सड़क"));
    }
}
