using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;

namespace CivicPulse.Application.Complaints;

/// <summary>List columns needed to build a complaint list item.</summary>
internal sealed record ComplaintListRow(
    long Id,
    string Reference,
    string Title,
    string Address,
    ComplaintStatus Status,
    DateTime DueAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long CategoryId,
    long DepartmentId,
    string ZoneCode,
    bool Anonymous,
    long? AssignedOfficerId);

internal static class ComplaintListProjection
{
    public static IQueryable<ComplaintListRow> Rows(this IQueryable<Complaint> query) =>
        query.Select(c => new ComplaintListRow(
            c.Id,
            c.Reference,
            c.Title,
            c.Address,
            c.Status,
            c.DueAt,
            c.CreatedAt,
            c.UpdatedAt,
            c.CategoryId,
            c.DepartmentId,
            c.ZoneCode,
            c.Anonymous,
            c.AssignedOfficerId));
}
