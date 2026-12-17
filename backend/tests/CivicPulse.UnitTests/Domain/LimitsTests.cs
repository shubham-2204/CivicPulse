using CivicPulse.Domain;

namespace CivicPulse.UnitTests.Domain;

// Each constant against the PRD / TRD values named by IMP-039.
public sealed class LimitsTests
{
    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Title_MatchesPrdBounds()
    {
        Assert.Equal(5, Limits.TitleMinLength);
        Assert.Equal(120, Limits.TitleMaxLength);
    }

    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Description_MatchesPrdBounds()
    {
        Assert.Equal(15, Limits.DescriptionMinLength);
        Assert.Equal(2000, Limits.DescriptionMaxLength);
    }

    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Address_MatchesPrdBounds()
    {
        Assert.Equal(5, Limits.AddressMinLength);
        Assert.Equal(250, Limits.AddressMaxLength);
    }

    [Fact]
    [Trait("Req", "BR-LIF-05")]
    public void Note_MatchesPrdBounds()
    {
        Assert.Equal(5, Limits.NoteMinLength);
        Assert.Equal(1000, Limits.NoteMaxLength);
    }

    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Page_MatchesPrdBounds()
    {
        Assert.Equal(10, Limits.PageSize);
        Assert.Equal(10_000, Limits.PageMax);
    }

    [Fact]
    [Trait("Req", "KL-16")]
    public void AggregationCaps_MatchPrd()
    {
        Assert.Equal(1000, Limits.CsvMaxRows);
        Assert.Equal(1000, Limits.CommunityWindow);
        Assert.Equal(200, Limits.CommunityIssuesMax);
        Assert.Equal(5000, Limits.OpenWorkMax);
    }

    [Fact]
    [Trait("Req", "TA-01")]
    public void Photograph_MatchesPrdAndTrd()
    {
        Assert.Equal(5_242_880, Limits.PhotoMaxBytes);
        Assert.Equal(5000, Limits.PhotoMaxSidePixels);
        Assert.Equal(12_000_000, Limits.PhotoMaxTotalPixels);
    }

    [Fact]
    [Trait("Req", "BR-COM-05")]
    public void FeedRadius_MatchesPrd()
    {
        Assert.Equal(1, Limits.RadiusKmMin);
        Assert.Equal(50, Limits.RadiusKmMax);
        Assert.Equal(5, Limits.RadiusKmDefault);
    }

    [Fact]
    [Trait("Req", "BR-DUP-01")]
    public void DuplicateRadii_MatchPrd()
    {
        Assert.Equal(250, Limits.DuplicateSuggestionRadiusMeters);
        Assert.Equal(150, Limits.DuplicateLinkRadiusMeters);
    }

    [Fact]
    [Trait("Req", "BR-AUTH-08")]
    public void Session_MatchesPrd()
    {
        Assert.Equal(30, Limits.SessionMinutes);
    }

    [Fact]
    [Trait("Req", "BR-AUTH-02")]
    public void Password_MatchesPrd()
    {
        Assert.Equal(10, Limits.PasswordMinLength);
        Assert.Equal(72, Limits.PasswordMaxLength);
        Assert.Equal(72, Limits.PasswordMaxUtf8Bytes);
    }

    [Fact]
    [Trait("Req", "BR-LOC-01")]
    public void LocationRadii_MatchTrd()
    {
        Assert.Equal(4500, Limits.ZoneRadiusMeters);
        Assert.Equal(2000, Limits.ReverseFallbackRadiusMeters);
        Assert.Equal(6_371_000, Limits.EarthRadiusMeters);
    }
}
