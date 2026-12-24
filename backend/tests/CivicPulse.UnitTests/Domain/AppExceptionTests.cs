using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.UnitTests.Domain;

public sealed class AppExceptionTests
{
    private static readonly ErrorCode _sampleCode = new("SAMPLE_CODE");

    [Fact]
    [Trait("Req", "TD-06")]
    public void EachClass_IsAnAppExceptionAndCarriesItsCode()
    {
        AppException[] exceptions =
        [
            new ValidationException(_sampleCode),
            new ForbiddenException(_sampleCode),
            new NotFoundException(_sampleCode),
            new ConflictException(_sampleCode),
            new MethodNotAllowedException(_sampleCode),
            new UnauthenticatedException(_sampleCode),
        ];

        Assert.All(exceptions, exception => Assert.Equal(_sampleCode, exception.ErrorCode));
        Assert.All(exceptions, exception => Assert.IsAssignableFrom<AppException>(exception));
    }

    [Fact]
    [Trait("Req", "TRD-22.3")]
    public void ValidationException_CarriesTheFieldList()
    {
        var errors = new Dictionary<string, string[]>
        {
            ["title"] = ["Enter a title of at least 5 characters."],
            ["address"] = ["Enter an address of at least 5 characters."],
        };

        var exception = new ValidationException(_sampleCode, errors);

        Assert.Equal(2, exception.Errors.Count);
        Assert.Equal(errors["title"], exception.Errors["title"]);
        Assert.Equal(errors["address"], exception.Errors["address"]);
    }

    [Fact]
    [Trait("Req", "TRD-22.3")]
    public void ValidationException_WithoutFields_HasAnEmptyList()
    {
        Assert.Empty(new ValidationException(_sampleCode).Errors);
    }

    [Fact]
    [Trait("Req", "TRD-6.3")]
    public void ErrorCode_IsComparedByValue()
    {
        Assert.Equal(new ErrorCode("A"), new ErrorCode("A"));
        Assert.NotEqual(new ErrorCode("A"), new ErrorCode("B"));
        Assert.Equal("A", new ErrorCode("A").Value);
    }
}
