using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Lifecycle;

namespace CivicPulse.Application.Complaints;

internal static class ComplaintListMapper
{
    public static ComplaintListItem ToListItem(
        Complaint complaint,
        Category category,
        Department department,
        string? officerName,
        DateTime nowUtc)
    {
        return ToListItem(
            complaint.Id,
            complaint.Reference,
            complaint.Title,
            complaint.Address,
            complaint.Status,
            complaint.DueAt,
            complaint.CreatedAt,
            complaint.UpdatedAt,
            category,
            department,
            complaint.ZoneCode,
            complaint.Anonymous,
            officerName,
            nowUtc);
    }

    public static ComplaintListItem ToListItem(
        ComplaintListRow row,
        Category category,
        Department department,
        string? officerName,
        DateTime nowUtc)
    {
        return ToListItem(
            row.Id,
            row.Reference,
            row.Title,
            row.Address,
            row.Status,
            row.DueAt,
            row.CreatedAt,
            row.UpdatedAt,
            category,
            department,
            row.ZoneCode,
            row.Anonymous,
            officerName,
            nowUtc);
    }

    private static ComplaintListItem ToListItem(
        long id,
        string reference,
        string title,
        string address,
        ComplaintStatus status,
        DateTime dueAt,
        DateTime createdAt,
        DateTime updatedAt,
        Category category,
        Department department,
        string zoneCode,
        bool anonymous,
        string? officerName,
        DateTime nowUtc)
    {
        return new ComplaintListItem(
            id,
            reference,
            title,
            address,
            ComplaintStatusLiteral.ToLiteral(status),
            SlaCalculator.IsOverdue(status, dueAt, nowUtc),
            dueAt,
            createdAt,
            updatedAt,
            new CategoryRef(category.Id, category.Code, category.Name),
            new DepartmentRef(department.Id, department.Code, department.Name),
            zoneCode,
            anonymous,
            officerName);
    }

    public static string ReportedBy(Complaint complaint, bool viewerIsOwner)
    {
        if (viewerIsOwner)
        {
            return "YOU";
        }

        return complaint.Anonymous ? "ANONYMOUS" : "REGISTERED";
    }

    public static ComplaintActorKind? ResolveActorKind(
        UserRole role,
        bool isOwner,
        bool isAssignedOfficer)
    {
        if (role == UserRole.Administrator)
        {
            return ComplaintActorKind.Administrator;
        }

        if (isAssignedOfficer)
        {
            return ComplaintActorKind.AssignedOfficer;
        }

        if (isOwner)
        {
            return ComplaintActorKind.Owner;
        }

        return null;
    }

    public static IReadOnlyList<string> ActionsFor(
        ComplaintActorKind? actor,
        ComplaintStatus status,
        bool isDeleted,
        bool includeRestore)
    {
        if (actor is null)
        {
            return Array.Empty<string>();
        }

        var actions = ComplaintStateMachine.Available(actor.Value, status, isDeleted);
        return actions
            .Where(a => includeRestore || a != ComplaintAction.Restore)
            .Select(ComplaintActionLiteral.ToApi)
            .ToArray();
    }
}
