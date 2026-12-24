using System.Text;
using CivicPulse.Application.Validation;
using CivicPulse.Domain;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.UnitTests.Security;

public sealed class PasswordRuleTests
{
    [Theory]
    [Trait("Req", "IMP-067")]
    [Trait("Req", "BR-AUTH-02")]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(72, true)]
    [InlineData(73, false)]
    public void Length_Boundaries(int length, bool expected)
    {
        var password = new string('a', length);
        Assert.Equal(expected, PasswordRule.IsValid(password));
    }

    [Fact]
    [Trait("Req", "IMP-067")]
    [Trait("Req", "BR-AUTH-02")]
    public void Utf8ByteLimit_RejectsMultiByteOver72Bytes()
    {
        // 24 Devanagari letters × 3 bytes = 72 bytes, length 24 — valid.
        var exactly72 = new string('अ', 24);
        Assert.Equal(72, Encoding.UTF8.GetByteCount(exactly72));
        Assert.True(PasswordRule.IsValid(exactly72));

        // 25 × 3 = 75 bytes — invalid even though length is 25 (< 72 chars).
        var overBytes = new string('अ', 25);
        Assert.True(overBytes.Length < Limits.PasswordMaxLength);
        Assert.False(PasswordRule.IsValid(overBytes));
    }

    [Fact]
    [Trait("Req", "IMP-067")]
    public void EnsureValid_ThrowsValidationFailed()
    {
        var exception = Assert.Throws<ValidationException>(() => PasswordRule.EnsureValid("short"));
        Assert.Equal(ErrorCodes.ValidationFailed.Code, exception.ErrorCode);
        Assert.Contains("password", exception.Errors.Keys);
    }
}
