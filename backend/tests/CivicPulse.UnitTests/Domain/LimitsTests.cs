using CivicPulse.Application.Administration;
using CivicPulse.Application.Community;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Officer;
using CivicPulse.Application.Validation;
using CivicPulse.Domain;
using CivicPulse.Infrastructure.Configuration;
using CivicPulse.Infrastructure.Imaging;

namespace CivicPulse.UnitTests.Domain;

// Each constant against the PRD / TRD values named by IMP-039.
public sealed class LimitsTests
{
    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Title_MatchesPrdBounds()
    {
        Assert.Equal(5, DomainLimits.TitleMinLength);
        Assert.Equal(120, DomainLimits.TitleMaxLength);
    }

    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Description_MatchesPrdBounds()
    {
        Assert.Equal(15, DomainLimits.DescriptionMinLength);
        Assert.Equal(2000, DomainLimits.DescriptionMaxLength);
    }

    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Address_MatchesPrdBounds()
    {
        Assert.Equal(5, DomainLimits.AddressMinLength);
        Assert.Equal(250, DomainLimits.AddressMaxLength);
    }

    [Fact]
    [Trait("Req", "BR-LIF-05")]
    public void Note_MatchesPrdBounds()
    {
        Assert.Equal(5, DomainLimits.NoteMinLength);
        Assert.Equal(1000, DomainLimits.NoteMaxLength);
    }

    [Fact]
    [Trait("Req", "PRD-9.18")]
    public void Page_MatchesPrdBounds()
    {
        Assert.Equal(10, ListQuery.PageSize);
        Assert.Equal(10_000, ListQuery.PageMax);
    }

    [Fact]
    [Trait("Req", "KL-16")]
    public void AggregationCaps_MatchPrd()
    {
        Assert.Equal(1000, ExportComplaintsCsv.MaxRows);
        Assert.Equal(1000, CommunityWindow.MostRecentComplaints);
        Assert.Equal(200, CommunityWindow.MaxIssueCards);
        Assert.Equal(5000, GetInsights.OpenWorkMax);
        Assert.Equal(5000, GetAdminDashboard.OpenWorkMax);
        Assert.Equal(5000, GetOfficerDashboard.OpenWorkMax);
    }

    [Fact]
    [Trait("Req", "TA-01")]
    public void Photograph_MatchesPrdAndTrd()
    {
        Assert.Equal(5_242_880, SkiaImageSanitizer.PhotoMaxBytes);
        Assert.Equal(5000, SkiaImageSanitizer.PhotoMaxSidePixels);
        Assert.Equal(12_000_000, SkiaImageSanitizer.PhotoMaxTotalPixels);
    }

    [Fact]
    [Trait("Req", "BR-COM-05")]
    public void FeedRadius_MatchesPrd()
    {
        Assert.Equal(1, CommunityArea.RadiusKmMin);
        Assert.Equal(50, CommunityArea.RadiusKmMax);
        Assert.Equal(5, CommunityArea.RadiusKmDefault);
    }

    [Fact]
    [Trait("Req", "BR-DUP-01")]
    public void DuplicateRadii_MatchPrd()
    {
        Assert.Equal(250, DomainLimits.DuplicateSuggestionRadiusMeters);
        Assert.Equal(150, DomainLimits.DuplicateLinkRadiusMeters);
    }

    [Fact]
    [Trait("Req", "BR-AUTH-08")]
    public void Session_MatchesPrd()
    {
        Assert.Equal(30, new SecurityOptions().SessionMinutes);
    }

    [Fact]
    [Trait("Req", "BR-AUTH-02")]
    public void Password_MatchesPrd()
    {
        Assert.Equal(10, PasswordRule.MinLength);
        Assert.Equal(72, PasswordRule.MaxLength);
        Assert.Equal(72, PasswordRule.MaxUtf8Bytes);
    }

    [Fact]
    [Trait("Req", "BR-LOC-01")]
    public void LocationRadii_MatchTrd()
    {
        Assert.Equal(4500, ZoneResolver.ZoneRadiusMeters);
        Assert.Equal(2000, ReverseGeocode.FallbackRadiusMeters);
        Assert.Equal(6_371_000, DomainLimits.EarthRadiusMeters);
    }
}
