using CivicPulse.Infrastructure.Security;
using Microsoft.Extensions.Time.Testing;

namespace CivicPulse.UnitTests.Security;

public sealed class JwtSessionTokenServiceTests
{
    [Fact]
    [Trait("Req", "IMP-070")]
    [Trait("Req", "TD-07")]
    public async Task Issue_AndValidate_RoundTrip()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        var sut = new JwtSessionTokenService(key, clock);
        var sessionId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var expires = clock.GetUtcNow().AddMinutes(30);

        var token = sut.Issue(99, sessionId, expires);
        var result = await sut.ValidateAsync(token, TestContext.Current.CancellationToken);

        Assert.True(result.IsValid);
        Assert.Equal(99, result.UserId);
        Assert.Equal(sessionId, result.SessionId);
    }

    [Fact]
    [Trait("Req", "IMP-070")]
    public async Task ExpiredToken_IsInvalid()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));
        var key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        var sut = new JwtSessionTokenService(key, clock);
        var token = sut.Issue(1, Guid.NewGuid(), clock.GetUtcNow().AddMinutes(30));

        clock.Advance(TimeSpan.FromMinutes(31));
        Assert.False((await sut.ValidateAsync(token, TestContext.Current.CancellationToken)).IsValid);
    }

    [Fact]
    [Trait("Req", "IMP-070")]
    public async Task TamperedToken_IsInvalid()
    {
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        var sut = new JwtSessionTokenService(key, clock);
        var token = sut.Issue(1, Guid.NewGuid(), clock.GetUtcNow().AddMinutes(30));
        var tampered = token[..^4] + "xxxx";

        Assert.False((await sut.ValidateAsync(tampered, TestContext.Current.CancellationToken)).IsValid);
    }
}
