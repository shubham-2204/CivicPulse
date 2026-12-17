using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Infrastructure.Persistence;

public sealed class EfComplaintTextSearch : IComplaintTextSearch
{
    public IQueryable<Complaint> MatchTitleOrReference(IQueryable<Complaint> source, string queryText)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(queryText);

        var pattern = LikePattern.Contains(queryText);
        return source.Where(c =>
            EF.Functions.Like(c.Title, pattern, "!")
            || EF.Functions.Like(c.Reference, pattern, "!"));
    }
}
