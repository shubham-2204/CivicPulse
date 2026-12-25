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

// Each constant is pinned to the product limit it enforces.
public sealed class LimitsTests
{
    [Fact]
    public void Title_MatchesPrdBounds()
    {
        Assert.Equal(5, DomainLimits.TitleMinLength);
        Assert.Equal(120, DomainLimits.TitleMaxLength);
    }

    [Fact]
    public void Description_MatchesPrdBounds()
    {
        Assert.Equal(15, DomainLimits.DescriptionMinLength);
        Assert.Equal(2000, DomainLimits.DescriptionMaxLength);
    }

    [Fact]
    public void Address_MatchesPrdBounds()
    {
        Assert.Equal(5, DomainLimits.AddressMinLength);
        Assert.Equal(250, DomainLimits.AddressMaxLength);
    }

    [Fact]
    public void Note_MatchesPrdBounds()
    {
        Assert.Equal(5, DomainLimits.NoteMinLength);
        Assert.Equal(1000, DomainLimits.NoteMaxLength);
    }

    [Fact]
    public void Page_MatchesPrdBounds()
    {
        Assert.Equal(10, ListQuery.PageSize);
        Assert.Equal(10_000, ListQuery.PageMax);
    }

    [Fact]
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
    public void Photograph_MatchesPrdAndTrd()
    {
        Assert.Equal(5_242_880, SkiaImageSanitizer.PhotoMaxBytes);
        Assert.Equal(5000, SkiaImageSanitizer.PhotoMaxSidePixels);
        Assert.Equal(12_000_000, SkiaImageSanitizer.PhotoMaxTotalPixels);
    }

    [Fact]
    public void FeedRadius_MatchesPrd()
    {
        Assert.Equal(1, CommunityArea.RadiusKmMin);
        Assert.Equal(50, CommunityArea.RadiusKmMax);
        Assert.Equal(5, CommunityArea.RadiusKmDefault);
    }

    [Fact]
    public void DuplicateRadii_MatchPrd()
    {
        Assert.Equal(250, DomainLimits.DuplicateSuggestionRadiusMeters);
        Assert.Equal(150, DomainLimits.DuplicateLinkRadiusMeters);
    }

    [Fact]
    public void Session_MatchesPrd()
    {
        Assert.Equal(30, new SecurityOptions().SessionMinutes);
    }

    [Fact]
    public void Password_MatchesPrd()
    {
        Assert.Equal(10, PasswordRule.MinLength);
        Assert.Equal(72, PasswordRule.MaxLength);
        Assert.Equal(72, PasswordRule.MaxUtf8Bytes);
    }

    [Fact]
    public void LocationRadii_MatchTrd()
    {
        Assert.Equal(4500, ZoneResolver.ZoneRadiusMeters);
        Assert.Equal(2000, ReverseGeocode.FallbackRadiusMeters);
        Assert.Equal(6_371_000, DomainLimits.EarthRadiusMeters);
    }
}
