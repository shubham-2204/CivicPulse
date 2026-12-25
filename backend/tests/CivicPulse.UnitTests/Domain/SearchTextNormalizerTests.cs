using CivicPulse.Domain;

namespace CivicPulse.UnitTests.Domain;

public sealed class SearchTextNormalizerTests
{
    [Theory]
    [InlineData("Malviya Nagar", "malviyanagar")]
    [InlineData("malviyanagar", "malviyanagar")]
    [InlineData("A-1", "a1")]
    public void Normalize_keeps_letters_and_digits_lowercased(string input, string expected)
    {
        Assert.Equal(expected, SearchTextNormalizer.Normalize(input));
    }

    [Fact]
    public void Normalize_folds_devanagari_spacing_identically()
    {
        Assert.Equal(SearchTextNormalizer.Normalize("मालवीय नगर"), SearchTextNormalizer.Normalize("मालवीयनगर"));
        Assert.False(string.IsNullOrEmpty(SearchTextNormalizer.Normalize("मालवीय नगर")));
    }
}
