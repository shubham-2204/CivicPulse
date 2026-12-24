using CivicPulse.Application.Complaints;
using CivicPulse.Domain;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.UnitTests.Complaints;

public sealed class ListQueryTests
{
    [Theory]
    [Trait("Req", "IMP-113")]
    [InlineData(-1)]
    [InlineData(10_001)]
    public void Validate_rejects_page_outside_bounds(int page)
    {
        var ex = Assert.Throws<ValidationException>(() =>
            ListQuery.Validate(new ComplaintFilter { Page = page }));
        Assert.Equal(ErrorCodes.PageInvalid.Code, ex.ErrorCode);
    }

    [Fact]
    [Trait("Req", "IMP-113")]
    public void Validate_rejects_unknown_status_after_page()
    {
        var ex = Assert.Throws<ValidationException>(() =>
            ListQuery.Validate(new ComplaintFilter { Page = 0, Status = "NOPE" }));
        Assert.Equal(ErrorCodes.StatusFilterInvalid.Code, ex.ErrorCode);
    }

    [Fact]
    [Trait("Req", "IMP-113")]
    public void Validate_accepts_empty_status_and_boundary_pages()
    {
        ListQuery.Validate(new ComplaintFilter { Page = 0 });
        ListQuery.Validate(new ComplaintFilter { Page = Limits.PageMax, Status = "REPORTED" });
    }

    [Fact]
    [Trait("Req", "IMP-113")]
    public void ToPage_zero_items_has_zero_pages()
    {
        var page = ListQuery.ToPage(Array.Empty<int>(), page: 50, totalItems: 0);
        Assert.Equal(0, page.TotalPages);
        Assert.Equal(50, page.Page);
        Assert.Equal(Limits.PageSize, page.PageSize);
    }

    [Fact]
    [Trait("Req", "IMP-110")]
    public void Action_literals_match_api_contract()
    {
        Assert.Equal("confirm", ComplaintActionLiteral.ToApi(ComplaintAction.Confirm));
        Assert.Equal("reopen", ComplaintActionLiteral.ToApi(ComplaintAction.Reopen));
        Assert.Equal("delete", ComplaintActionLiteral.ToApi(ComplaintAction.SoftDelete));
        Assert.Equal("restore", ComplaintActionLiteral.ToApi(ComplaintAction.Restore));
        Assert.Equal("start", ComplaintActionLiteral.ToApi(ComplaintAction.StartWork));
    }
}
