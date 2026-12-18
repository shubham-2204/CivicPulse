using CivicPulse.Domain;

namespace CivicPulse.Application.Community;

/// <summary>
/// Named place for the provisional community window and issue cap (TA-03).
/// </summary>
public static class CommunityWindow
{
    public const int MostRecentComplaints = Limits.CommunityWindow;

    public const int MaxIssueCards = Limits.CommunityIssuesMax;
}
