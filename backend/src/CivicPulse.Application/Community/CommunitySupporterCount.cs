namespace CivicPulse.Application.Community;

/// <summary>
/// Named place for the provisional per-complaint supporter count (TA-04).
/// The representative complaint's supports are counted; supports on other
/// complaints of the same issue are not added.
/// </summary>
public static class CommunitySupporterCount
{
    public static int ForComplaint(IReadOnlyDictionary<long, int> countsByComplaintId, long complaintId)
    {
        ArgumentNullException.ThrowIfNull(countsByComplaintId);
        return countsByComplaintId.TryGetValue(complaintId, out var count) ? count : 0;
    }
}
