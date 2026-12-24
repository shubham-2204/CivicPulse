using CivicPulse.Application.Insights;

namespace CivicPulse.UnitTests.Insights;

public sealed class CsvCellTests
{
    [Theory]
    [InlineData("=cmd|' /C calc'!A0", "'=cmd|' /C calc'!A0")]
    [InlineData("+1", "'+1")]
    [InlineData("-1", "'-1")]
    [InlineData("@SUM(1)", "'@SUM(1)")]
    [InlineData("   =hidden", "'   =hidden")]
    [Trait("Req", "BR-INS-06")]
    public void Safe_PrefixesFormulaStarters(string input, string expected)
    {
        Assert.Equal(expected, CsvCell.Safe(input));
    }

    [Theory]
    [InlineData("\tTAB")]
    [InlineData("\rCR")]
    [InlineData("\nLF")]
    [Trait("Req", "BR-INS-06")]
    public void Safe_PrefixesControlStarters(string input)
    {
        Assert.Equal("'" + input, CsvCell.Safe(input));
    }

    [Fact]
    [Trait("Req", "BR-INS-06")]
    public void Safe_LeavesOrdinaryText()
    {
        Assert.Equal("Road repair", CsvCell.Safe("Road repair"));
        Assert.Equal("सड़क", CsvCell.Safe("सड़क"));
    }

    [Fact]
    [Trait("Req", "TD-26")]
    public void Quote_EnclosesAndDoublesInternalQuotes()
    {
        Assert.Equal("\"a,b\"", CsvCell.Quote("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", CsvCell.Quote("say \"hi\""));
    }

    [Fact]
    [Trait("Req", "EC-50")]
    public void Format_AppliesSafeThenQuote()
    {
        Assert.Equal("\"'=cmd\"", CsvCell.Format("=cmd"));
        Assert.Equal("\"hello\"", CsvCell.Format("hello"));
    }
}
