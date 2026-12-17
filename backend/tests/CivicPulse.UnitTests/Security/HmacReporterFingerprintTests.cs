using System.Security.Cryptography;
using System.Text;
using CivicPulse.Infrastructure.Security;

namespace CivicPulse.UnitTests.Security;

public sealed class HmacReporterFingerprintTests
{
    [Fact]
    [Trait("Req", "IMP-069")]
    [Trait("Req", "TD-14")]
    public void ForAccount_MatchesIndependentHmac()
    {
        var key = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        var sut = new HmacReporterFingerprint(key);

        var actual = sut.ForAccount(42);
        var expected = Independent(key, 42);

        Assert.Equal(64, actual.Length);
        Assert.Equal(expected, actual);
        Assert.Equal(actual, actual.ToLowerInvariant());
    }

    [Fact]
    [Trait("Req", "IMP-069")]
    public void DifferentKey_DifferentFingerprint()
    {
        var keyA = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
        var keyB = Enumerable.Range(2, 32).Select(i => (byte)i).ToArray();

        Assert.NotEqual(
            new HmacReporterFingerprint(keyA).ForAccount(7),
            new HmacReporterFingerprint(keyB).ForAccount(7));
    }

    private static string Independent(byte[] key, long accountId)
    {
        var payload = Encoding.UTF8.GetBytes("reporter:" + accountId);
        var hash = HMACSHA256.HashData(key, payload);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
