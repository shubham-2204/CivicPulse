using CivicPulse.Domain.Complaints;
using CivicPulse.Infrastructure.Security;
using CivicPulse.UnitTests.TestDoubles;

namespace CivicPulse.UnitTests.Domain;

public sealed class ReferenceNumberTests
{
    [Fact]
    [Trait("Req", "BR-RPT-03")]
    public void Create_Format_IsCpYearTwelveUpperHex()
    {
        var random = new FakeRandomSource(0x1A, 0x2B, 0x3C, 0x4D, 0x5E, 0x6F);
        var reference = ReferenceNumber.Create(2026, random);
        Assert.Equal("CP-2026-1A2B3C4D5E6F", reference);
    }

    [Fact]
    [Trait("Req", "BR-RPT-03")]
    public void Create_DifferentBytes_ProduceDifferentReferences()
    {
        var a = ReferenceNumber.Create(2026, new FakeRandomSource(1, 2, 3, 4, 5, 6));
        var b = ReferenceNumber.Create(2026, new FakeRandomSource(9, 8, 7, 6, 5, 4));
        Assert.NotEqual(a, b);
    }

    [Theory]
    [InlineData("CP-2026-1A2B3C4D5E6F", "CP-2026-1A2B3C4D5E6F")]
    [InlineData("  cp-2026-1a2b3c4d5e6f  ", "CP-2026-1A2B3C4D5E6F")]
    [InlineData("a", "A")]
    [Trait("Req", "BR-PUB-01")]
    public void TryNormalizeForLookup_AcceptsCaseAndSpaces(string input, string expected)
    {
        Assert.True(ReferenceNumber.TryNormalizeForLookup(input, out var normalized));
        Assert.Equal(expected, normalized);
    }

    [Fact]
    [Trait("Req", "BR-PUB-01")]
    public void TryNormalizeForLookup_Rejects41Characters()
    {
        var input = new string('A', 41);
        Assert.False(ReferenceNumber.TryNormalizeForLookup(input, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("CP 2026")]
    [InlineData("CP_2026_ABC")]
    [InlineData(null)]
    [Trait("Req", "BR-PUB-01")]
    public void TryNormalizeForLookup_RejectsBadInput(string? input)
    {
        Assert.False(ReferenceNumber.TryNormalizeForLookup(input, out _));
    }

    [Fact]
    [Trait("Req", "TRD-6.5")]
    public void CryptoRandomSource_FillsBuffer()
    {
        var buffer = new byte[6];
        new CryptoRandomSource().Fill(buffer);
        Assert.Contains(buffer, b => b != 0);
    }
}
