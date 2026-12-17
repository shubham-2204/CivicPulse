using CivicPulse.Domain.Entities;

namespace CivicPulse.Application.Complaints;

/// <summary>
/// SQL-scoped complaint queries per role (TRD §6.4, §10.3 layer 4; PRD BR-LST-05).
/// </summary>
public static class ComplaintScope
{
    public static IQueryable<Complaint> OwnActive(
        IQueryable<Complaint> source,
        long userId,
        string reporterFingerprint)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);

        return source.Where(c =>
            c.DeletedAt == null
            && (c.ReporterId == userId || c.ReporterFingerprint == reporterFingerprint));
    }

    public static IQueryable<Complaint> OwnDeleted(
        IQueryable<Complaint> source,
        long userId,
        string reporterFingerprint)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(reporterFingerprint);

        return source.Where(c =>
            c.DeletedAt != null
            && (c.ReporterId == userId || c.ReporterFingerprint == reporterFingerprint));
    }

    public static IQueryable<Complaint> AssignedTo(IQueryable<Complaint> source, long officerId)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Where(c =>
            c.DeletedAt == null && c.AssignedOfficerId == officerId);
    }

    public static IQueryable<Complaint> AllActive(IQueryable<Complaint> source)
    {
        ArgumentNullException.ThrowIfNull(source);

        return source.Where(c => c.DeletedAt == null);
    }
}
