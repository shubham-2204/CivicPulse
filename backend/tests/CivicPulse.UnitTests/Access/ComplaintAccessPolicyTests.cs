using CivicPulse.Application.Access;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Infrastructure.Security;
using CivicPulse.UnitTests.Builders;

namespace CivicPulse.UnitTests.Access;

public sealed class ComplaintAccessPolicyTests
{
    private readonly byte[] _key = Convert.FromBase64String(
        Convert.ToBase64String(Enumerable.Repeat((byte)7, 32).ToArray()));
    private readonly HmacReporterFingerprint _fingerprint;
    private readonly ComplaintAccessPolicy _policy;

    public ComplaintAccessPolicyTests()
    {
        _fingerprint = new HmacReporterFingerprint(_key);
        _policy = new ComplaintAccessPolicy(_fingerprint);
    }

    [Fact]
    [Trait("Req", "IMP-079")]
    public void Exists_False_WhenMissingOrDeleted()
    {
        Assert.False(ComplaintAccessPolicy.Exists(null));

        var deleted = ComplaintBuilder.Reported(
            reporterId: 10,
            reporterFingerprint: _fingerprint.ForAccount(10),
            deletedAtUtc: DateTime.UtcNow);
        Assert.False(ComplaintAccessPolicy.Exists(deleted));
    }

    [Fact]
    [Trait("Req", "IMP-079")]
    public void IsOwner_NamedReporter_OnlyCitizen()
    {
        var complaint = ComplaintBuilder.Reported(
            reporterId: 10,
            reporterFingerprint: _fingerprint.ForAccount(99));

        Assert.True(_policy.IsOwner(10, UserRole.Citizen, complaint));
        Assert.False(_policy.IsOwner(10, UserRole.Officer, complaint));
        Assert.False(_policy.IsOwner(11, UserRole.Citizen, complaint));
    }

    [Fact]
    [Trait("Req", "IMP-079")]
    public void IsOwner_AnonymousFingerprintMatch()
    {
        var ownerId = 42L;
        var complaint = ComplaintBuilder.Reported(
            reporterId: 1,
            reporterFingerprint: _fingerprint.ForAccount(ownerId));

        Assert.True(_policy.IsOwner(ownerId, UserRole.Citizen, complaint));
        Assert.False(_policy.IsOwner(ownerId + 1, UserRole.Citizen, complaint));
    }

    [Fact]
    [Trait("Req", "IMP-079")]
    public void IsAssignedOfficer_RequiresOfficerRoleAndMatch()
    {
        var complaint = ComplaintBuilder.Assigned(
            officerId: 7,
            reporterId: 10,
            reporterFingerprint: _fingerprint.ForAccount(10));

        Assert.True(ComplaintAccessPolicy.IsAssignedOfficer(7, UserRole.Officer, complaint));
        Assert.False(ComplaintAccessPolicy.IsAssignedOfficer(7, UserRole.Citizen, complaint));
        Assert.False(ComplaintAccessPolicy.IsAssignedOfficer(8, UserRole.Officer, complaint));
    }

    [Fact]
    [Trait("Req", "IMP-079")]
    public void CanRead_OwnerAssignedOrAdministrator()
    {
        var complaint = ComplaintBuilder.Assigned(
            officerId: 7,
            reporterId: 10,
            reporterFingerprint: _fingerprint.ForAccount(10));

        Assert.True(_policy.CanRead(10, UserRole.Citizen, complaint));
        Assert.True(_policy.CanRead(7, UserRole.Officer, complaint));
        Assert.True(_policy.CanRead(99, UserRole.Administrator, complaint));
        Assert.False(_policy.CanRead(11, UserRole.Citizen, complaint));
        Assert.False(_policy.CanRead(8, UserRole.Officer, complaint));
    }

    [Fact]
    [Trait("Req", "IMP-079")]
    public void EnsureCanRead_MapsNotFoundAndForbidden()
    {
        Assert.Throws<NotFoundException>(() =>
            _policy.EnsureCanRead(1, UserRole.Citizen, null));

        var deleted = ComplaintBuilder.Reported(
            reporterId: 10,
            reporterFingerprint: _fingerprint.ForAccount(10),
            deletedAtUtc: DateTime.UtcNow);
        var deletedEx = Assert.Throws<NotFoundException>(() =>
            _policy.EnsureCanRead(10, UserRole.Citizen, deleted));
        Assert.Equal(ErrorCodes.ReportNotFound.Code, deletedEx.ErrorCode);

        var complaint = ComplaintBuilder.Reported(
            reporterId: 10,
            reporterFingerprint: _fingerprint.ForAccount(10));
        var forbidden = Assert.Throws<ForbiddenException>(() =>
            _policy.EnsureCanRead(11, UserRole.Citizen, complaint));
        Assert.Equal(ErrorCodes.ReportNotAvailable.Code, forbidden.ErrorCode);
    }
}
