using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Complaints;

/// <summary>Oldest open complaints, capped the same way dashboards and insights already bound work.</summary>
internal static class ComplaintOpenWork
{
    public static IQueryable<Complaint> Bounded(
        IQueryable<Complaint> scope,
        ComplaintStatus[] openStatuses,
        int max)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(openStatuses);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max);

        return scope
            .Where(c => openStatuses.Contains(c.Status))
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(max);
    }
}
