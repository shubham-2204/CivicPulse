using CivicPulse.Application.Locations;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Locations;

namespace CivicPulse.UnitTests.Locations;

public sealed class SearchLocalitiesTests
{
    private readonly SearchLocalities _search = new(new JsonGazetteer(GazetteerTestFixture.Invented()));

    [Fact]
    [Trait("Req", "IMP-106")]
    [Trait("Req", "API-13")]
    public void Starts_with_rank_beats_contains()
    {
        var result = _search.Execute("Mal");
        Assert.Equal("L1", result.Items[0].Code);
        Assert.Contains("Zone One", result.Items[0].LabelEn, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Hindi_query_matches()
    {
        var result = _search.Execute("आमेर");
        Assert.Equal("L3", Assert.Single(result.Items).Code);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Alias_matches_like_a_name()
    {
        var starts = _search.Execute("royal");
        Assert.Equal("L2", Assert.Single(starts.Items).Code);
        Assert.Equal("Raja Park", starts.Items[0].NameEn);

        var contains = _search.Execute("garden");
        Assert.Equal("L2", Assert.Single(contains.Items).Code);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Unknown_query_returns_empty()
    {
        Assert.Empty(_search.Execute("Nowhere Town").Items);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Fewer_than_two_folded_characters_returns_empty()
    {
        Assert.Empty(_search.Execute("a").Items);
        Assert.Empty(_search.Execute(" ").Items);
    }

    [Fact]
    [Trait("Req", "IMP-106")]
    public void Query_over_150_is_validation_error()
    {
        var ex = Assert.Throws<ValidationException>(() => _search.Execute(new string('a', 151)));
        Assert.Equal(ErrorCodes.ValidationFailed.Code, ex.ErrorCode);
        Assert.Equal(["TOO_LONG"], ex.Errors["q"]);
    }
}
