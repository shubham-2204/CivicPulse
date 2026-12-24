using CivicPulse.Domain;
using CivicPulse.Domain.Errors;

namespace CivicPulse.UnitTests.Domain;

public sealed class MessageCatalogueTests
{
    private readonly MessageCatalogue _catalogue = new();

    [Fact]
    [Trait("Req", "NFR-MNT-05")]
    public void GetEnglishDetail_ReturnsTheCatalogueText()
    {
        Assert.Equal(
            ErrorCodes.InvalidCredentials.EnglishDetail,
            _catalogue.GetEnglishDetail(ErrorCodes.InvalidCredentials));
    }

    [Fact]
    [Trait("Req", "TRD-6.3")]
    public void GetErrorClass_ReturnsTheCatalogueClass()
    {
        Assert.Equal(ErrorClass.TooLarge, _catalogue.GetErrorClass(ErrorCodes.PayloadTooLarge));
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void GetEnglishDetail_CoversEveryCatalogueCode()
    {
        Assert.All(
            ErrorCodes.All,
            entry => Assert.Equal(entry.EnglishDetail, _catalogue.GetEnglishDetail(entry.Code)));
    }

    [Fact]
    [Trait("Req", "TRD-8.4")]
    public void GetEnglishDetail_UnknownCode_Throws()
    {
        Assert.Throws<ArgumentException>(() => _catalogue.GetEnglishDetail(new ErrorCode("UNKNOWN")));
    }
}
