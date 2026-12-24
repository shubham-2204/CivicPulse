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
        return new ComplaintListItem(
            complaint.Id,
            complaint.Reference,
            complaint.Title,
            complaint.Address,
            ComplaintStatusLiteral.ToLiteral(complaint.Status),
            SlaCalculator.IsOverdue(complaint.Status, complaint.DueAt, nowUtc),
            complaint.DueAt,
            complaint.CreatedAt,
            complaint.UpdatedAt,
            new CategoryRef(category.Id, category.Code, category.Name),
            new DepartmentRef(department.Id, department.Code, department.Name),
            complaint.ZoneCode,
            complaint.Anonymous,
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
