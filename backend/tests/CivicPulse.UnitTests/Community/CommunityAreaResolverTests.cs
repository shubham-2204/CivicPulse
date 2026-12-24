using CivicPulse.Application.Community;
using CivicPulse.Domain;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.UnitTests.Community;

public sealed class CommunityAreaResolverTests
{
    [Fact]
    [Trait("Req", "IMP-151")]
    [Trait("Req", "BR-COM-05")]
    public void Request_coordinates_win_over_home_area()
    {
        var area = CommunityAreaResolver.Resolve("26.91", "75.78", "10", 26.8, 75.7);
        Assert.Equal(CommunityArea.Request, area.Source);
        Assert.Equal(26.91, area.Latitude);
        Assert.Equal(75.78, area.Longitude);
        Assert.Equal(10, area.RadiusKm);
    }

    [Fact]
    [Trait("Req", "IMP-152")]
    public void Home_area_is_used_when_request_has_no_coordinates()
    {
        var area = CommunityAreaResolver.Resolve(null, null, null, 26.85, 75.81);
        Assert.Equal(CommunityArea.Home, area.Source);
        Assert.Equal(26.85, area.Latitude);
        Assert.Equal(Limits.RadiusKmDefault, area.RadiusKm);
    }

    [Fact]
    [Trait("Req", "IMP-152")]
    public void City_is_used_when_no_request_or_home_area()
    {
        var area = CommunityAreaResolver.Resolve(null, null, "8", null, null);
        Assert.Equal(CommunityArea.City, area.Source);
        Assert.Null(area.Latitude);
        Assert.Equal(8, area.RadiusKm);
        Assert.False(area.HasCentre);
    }

    [Theory]
    [InlineData("26.9", null, "5")]
    [InlineData(null, "75.8", "5")]
    [InlineData("91", "75.8", "5")]
    [InlineData("26.9", "181", "5")]
    [InlineData("26.9", "75.8", "0")]
    [InlineData("26.9", "75.8", "51")]
    [InlineData("abc", "75.8", "5")]
    [Trait("Req", "EC-54")]
    public void Invalid_or_half_supplied_area_is_rejected(string? lat, string? lon, string? radius)
    {
        var error = Assert.Throws<ValidationException>(
            () => CommunityAreaResolver.Resolve(lat, lon, radius, null, null));
        Assert.Equal(ErrorCodes.AreaInvalid.Code, error.ErrorCode);
    }

    [Fact]
    [Trait("Req", "TA-03")]
    public void Window_and_cap_live_in_one_named_place()
    {
        Assert.Equal(1000, CommunityWindow.MostRecentComplaints);
        Assert.Equal(200, CommunityWindow.MaxIssueCards);
    }

    [Fact]
    [Trait("Req", "TA-04")]
    public void Supporter_count_is_per_complaint()
    {
        var counts = new Dictionary<long, int> { [11] = 3, [12] = 9 };
        Assert.Equal(3, CommunitySupporterCount.ForComplaint(counts, 11));
        Assert.Equal(0, CommunitySupporterCount.ForComplaint(counts, 99));
    }
}
