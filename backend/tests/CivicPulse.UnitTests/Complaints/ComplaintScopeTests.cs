using CivicPulse.Application.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.UnitTests.Builders;

namespace CivicPulse.UnitTests.Complaints;

public sealed class ComplaintScopeTests
{
    [Fact]
    [Trait("Req", "IMP-103")]
    public void OwnActive_includes_fingerprint_match_and_excludes_deleted()
    {
        var items = new List<Complaint>
        {
            ComplaintBuilder.Reported(reporterId: 10, reporterFingerprint: "fp-a", id: 1),
            ComplaintBuilder.Assigned(
                officerId: 20,
                reporterId: 99,
                reporterFingerprint: "fp-a",
                id: 2),
            ComplaintBuilder.Reported(
                reporterId: 10,
                reporterFingerprint: "fp-a",
                id: 3,
                deletedAtUtc: DateTime.UnixEpoch),
            ComplaintBuilder.Reported(reporterId: 11, reporterFingerprint: "fp-b", id: 4),
        }.AsQueryable();

        var scoped = ComplaintScope.OwnActive(items, userId: 10, reporterFingerprint: "fp-a")
            .Select(c => c.Id)
            .OrderBy(id => id)
            .ToArray();

        Assert.Equal([1L, 2L], scoped);
    }

    [Fact]
    [Trait("Req", "IMP-103")]
    public void AssignedTo_and_AllActive_filter_deleted()
    {
        var items = new List<Complaint>
        {
            ComplaintBuilder.Assigned(officerId: 5, id: 1),
            ComplaintBuilder.Assigned(
                officerId: 5,
                id: 2,
                deletedAtUtc: DateTime.UnixEpoch),
            ComplaintBuilder.Assigned(officerId: 6, id: 3),
        }.AsQueryable();

        Assert.Equal([1L], ComplaintScope.AssignedTo(items, 5).Select(c => c.Id).ToArray());
        Assert.Equal([1L, 3L], ComplaintScope.AllActive(items).Select(c => c.Id).OrderBy(x => x).ToArray());
    }
}
