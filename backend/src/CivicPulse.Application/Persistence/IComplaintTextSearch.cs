using CivicPulse.Domain.Entities;

namespace CivicPulse.Application.Persistence;

/// <summary>Title/reference search with literal %, _, ! (TRD §17.3).</summary>
public interface IComplaintTextSearch
{
    IQueryable<Complaint> MatchTitleOrReference(IQueryable<Complaint> source, string queryText);
}
