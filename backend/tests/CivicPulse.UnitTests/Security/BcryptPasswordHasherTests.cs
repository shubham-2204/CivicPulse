using CivicPulse.Infrastructure.Security;

namespace CivicPulse.UnitTests.Security;

public sealed class BcryptPasswordHasherTests
{
    [Fact]
    [Trait("Req", "IMP-067")]
    [Trait("Req", "TD-15")]
    public void Hash_Verifies_AndFitsVarchar100()
    {
        var hasher = new BcryptPasswordHasher(BcryptPasswordHasher.FastTestWorkFactor);
        const string password = "correct-horse";

        var hash = hasher.Hash(password);

        Assert.True(hash.Length <= 100);
        Assert.True(hasher.Verify(password, hash));
        Assert.False(hasher.Verify("wrong-password", hash));
    }

    [Fact]
    [Trait("Req", "IMP-067")]
    public void Verify_UnusableHash_ReturnsFalse()
    {
        var hasher = new BcryptPasswordHasher(BcryptPasswordHasher.FastTestWorkFactor);
        Assert.False(hasher.Verify("anything-long", "!"));
    }
}
