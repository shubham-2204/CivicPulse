using CivicPulse.Api.Contracts;
using CivicPulse.Application.Complaints;

namespace CivicPulse.Api.Mapping;

/// <summary>Maps complaint detail to the API-23 wire shape, including evidence download URLs.</summary>
internal static class ComplaintDetailMapper
{
    public static ComplaintDetailView ToView(ComplaintDetailResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new ComplaintDetailView(
            result.Id,
            result.Reference,
            result.Title,
            result.Address,
            result.Status,
            result.Overdue,
            result.DueAt,
            result.CreatedAt,
            result.UpdatedAt,
            result.Category,
            result.Department,
            result.ZoneCode,
            result.Anonymous,
            result.AssignedOfficerName,
            result.Description,
            result.Latitude,
            result.Longitude,
            result.ReportedBy,
            result.ResolvedAt,
            result.ClosedAt,
            result.Evidence.Select(item => ToEvidence(result.Id, item)).ToArray(),
            result.Timeline,
            result.Actions);
    }

    private static EvidenceView ToEvidence(long complaintId, EvidenceItem item) =>
        new(
            item.Id,
            item.Purpose,
            item.ContentType,
            item.Width,
            item.Height,
            item.CreatedAt,
            $"/api/v1/complaints/{complaintId}/evidence/{item.Id}");
}
