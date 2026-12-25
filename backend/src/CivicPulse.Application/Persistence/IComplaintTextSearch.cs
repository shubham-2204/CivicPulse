using CivicPulse.Domain.Entities;

namespace CivicPulse.Application.Persistence;

/// <summary>Title/reference search that treats %, _ and ! as literal characters.</summary>
public interface IComplaintTextSearch
{
    IQueryable<Complaint> MatchTitleOrReference(IQueryable<Complaint> source, string queryText);
}
