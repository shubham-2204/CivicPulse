using CivicPulse.Domain.Entities;

namespace CivicPulse.UnitTests.Builders;

/// <summary>
/// Builds complaints through public lifecycle methods. Generated ids are assigned
/// only by <see cref="ComplaintIdSetter"/>.
/// </summary>
internal static class ComplaintBuilder
{
    private static readonly DateTime _createdAtUtc =
        DateTime.SpecifyKind(DateTime.UnixEpoch, DateTimeKind.Utc);

    public static Complaint Reported(
        long reporterId = 10,
        string reporterFingerprint = "fingerprint",
        long? id = null,
        DateTime? deletedAtUtc = null)
    {
        var complaint = CreateReported(reporterId, reporterFingerprint);
        AssignIdIfRequested(complaint, id);
        SoftDeleteIfRequested(complaint, deletedAtUtc);
        return complaint;
    }

    public static Complaint Assigned(
        long officerId,
        long reporterId = 10,
        string reporterFingerprint = "fingerprint",
        long? id = null,
        DateTime? deletedAtUtc = null,
        long departmentId = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(officerId);

        var complaint = Reported(reporterId, reporterFingerprint, id);
        complaint.Assign(departmentId, officerId, Clock(1));
        SoftDeleteIfRequested(complaint, deletedAtUtc);
        return complaint;
    }

    public static Complaint InProgress(
        long officerId = 20,
        long reporterId = 10,
        string reporterFingerprint = "fingerprint",
        long? id = null)
    {
        var complaint = Assigned(officerId, reporterId, reporterFingerprint, id);
        complaint.StartWork(Clock(2));
        return complaint;
    }

    public static Complaint Resolved(
        long officerId = 20,
        long reporterId = 10,
        string reporterFingerprint = "fingerprint",
        long? id = null)
    {
        var complaint = InProgress(officerId, reporterId, reporterFingerprint, id);
        complaint.Resolve(Clock(3));
        return complaint;
    }

    private static Complaint CreateReported(long reporterId, string reporterFingerprint)
    {
        return Complaint.CreateReported(
            reference: "CP-TEST-BUILDER",
            details: new NewComplaintDetails(
                "Test complaint",
                "Test complaint description",
                "Test address line",
                26.9,
                75.8,
                1,
                false),
            departmentId: 1,
            reporterId: reporterId,
            reporterFingerprint: reporterFingerprint,
            zoneCode: "Z1",
            dueAtUtc: _createdAtUtc,
            createdAtUtc: _createdAtUtc);
    }

    private static void AssignIdIfRequested(Complaint complaint, long? id)
    {
        if (id is long generatedId)
        {
            ComplaintIdSetter.AssignGeneratedId(complaint, generatedId);
        }
    }

    private static void SoftDeleteIfRequested(Complaint complaint, DateTime? deletedAtUtc)
    {
        if (deletedAtUtc is DateTime deletedAt)
        {
            complaint.SoftDelete(deletedAt);
        }
    }

    private static DateTime Clock(int hours) => _createdAtUtc.AddHours(hours);
}
