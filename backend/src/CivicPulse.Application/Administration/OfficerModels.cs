namespace CivicPulse.Application.Administration;

public sealed record OfficerDepartmentRef(long Id, string Name);

public sealed record OfficerListItem(
    long Id,
    string DisplayName,
    string Email,
    OfficerDepartmentRef Department,
    bool Enabled,
    DateTime CreatedAt);

public sealed record OfficerListResult(IReadOnlyList<OfficerListItem> Items);
