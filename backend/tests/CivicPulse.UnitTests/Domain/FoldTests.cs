using CivicPulse.Domain;

namespace CivicPulse.UnitTests.Domain;

public sealed class FoldTests
{
    [Theory]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "TA-18")]
    [InlineData("Malviya Nagar", "malviyanagar")]
    [InlineData("malviyanagar", "malviyanagar")]
    [InlineData("A-1", "a1")]
    public void Apply_keeps_letters_and_digits_lowercased(string input, string expected)
    {
        Assert.Equal(expected, Fold.Apply(input));
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "TA-18")]
    public void Apply_folds_devanagari_spacing_identically()
    {
        Assert.Equal(Fold.Apply("मालवीय नगर"), Fold.Apply("मालवीयनगर"));
        Assert.False(string.IsNullOrEmpty(Fold.Apply("मालवीय नगर")));
    }
}
