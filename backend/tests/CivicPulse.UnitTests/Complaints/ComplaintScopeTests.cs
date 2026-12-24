using CivicPulse.Application.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;

namespace CivicPulse.UnitTests.Complaints;

public sealed class ComplaintScopeTests
{
    [Fact]
    [Trait("Req", "IMP-103")]
    public void OwnActive_includes_fingerprint_match_and_excludes_deleted()
    {
        var items = new List<Complaint>
        {
            Complaint.CreateForLifecycleTests(ComplaintStatus.Reported, id: 1, reporterId: 10, reporterFingerprint: "fp-a"),
            Complaint.CreateForLifecycleTests(ComplaintStatus.Assigned, id: 2, reporterId: 99, reporterFingerprint: "fp-a"),
            Complaint.CreateForLifecycleTests(
                ComplaintStatus.Reported,
                id: 3,
                reporterId: 10,
                reporterFingerprint: "fp-a",
                deletedAt: DateTime.UnixEpoch),
            Complaint.CreateForLifecycleTests(ComplaintStatus.Reported, id: 4, reporterId: 11, reporterFingerprint: "fp-b"),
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
            Complaint.CreateForLifecycleTests(ComplaintStatus.Assigned, id: 1, assignedOfficerId: 5),
            Complaint.CreateForLifecycleTests(
                ComplaintStatus.Assigned,
                id: 2,
                assignedOfficerId: 5,
                deletedAt: DateTime.UnixEpoch),
            Complaint.CreateForLifecycleTests(ComplaintStatus.Assigned, id: 3, assignedOfficerId: 6),
        }.AsQueryable();

        Assert.Equal([1L], ComplaintScope.AssignedTo(items, 5).Select(c => c.Id).ToArray());
        Assert.Equal([1L, 3L], ComplaintScope.AllActive(items).Select(c => c.Id).OrderBy(x => x).ToArray());
    }
}
