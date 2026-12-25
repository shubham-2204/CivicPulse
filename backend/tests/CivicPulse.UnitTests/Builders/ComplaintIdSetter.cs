using System.Reflection;
using CivicPulse.Domain.Entities;

namespace CivicPulse.UnitTests.Builders;

/// <summary>
/// Assigns the database-generated complaint id. Production code never sets <see cref="Complaint.Id"/>;
/// EF Core writes it after insert.
/// </summary>
internal static class ComplaintIdSetter
{
    public static void AssignGeneratedId(Complaint complaint, long id)
    {
        ArgumentNullException.ThrowIfNull(complaint);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);

        var setter = typeof(Complaint)
            .GetProperty(nameof(Complaint.Id), BindingFlags.Instance | BindingFlags.Public)
            ?.GetSetMethod(nonPublic: true);
        if (setter is null)
        {
            throw new InvalidOperationException("Complaint.Id has no setter.");
        }

        setter.Invoke(complaint, [id]);
    }
}
