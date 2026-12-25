using CivicPulse.Application.Persistence;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;

namespace CivicPulse.Application.Complaints;

/// <summary>Shared list filter for citizen, officer, administrator lists and CSV.</summary>
public sealed class ComplaintFilter
{
    public int Page { get; init; }

    public string? Status { get; init; }

    public string? Q { get; init; }

    public long? CategoryId { get; init; }
}

/// <summary>One query pipeline for the four complaint lists.</summary>
public static class ListQuery
{
    public const int PageSize = 10;
    public const int PageMax = 10_000;

    public static void Validate(ComplaintFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        if (filter.Page < 0 || filter.Page > PageMax)
        {
            throw new ValidationException(ErrorCodes.PageInvalid);
        }

        if (!string.IsNullOrEmpty(filter.Status))
        {
            try
            {
                _ = ComplaintStatusLiteral.FromLiteral(filter.Status);
            }
            catch (ArgumentException)
            {
                throw new ValidationException(ErrorCodes.StatusFilterInvalid);
            }
        }
    }

    public static IQueryable<Complaint> Apply(
        IQueryable<Complaint> scope,
        ComplaintFilter filter,
        IComplaintTextSearch? textSearch = null,
        bool applyCategory = false)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(filter);

        var query = scope;

        if (!string.IsNullOrEmpty(filter.Status))
        {
            var status = ComplaintStatusLiteral.FromLiteral(filter.Status);
            query = query.Where(c => c.Status == status);
        }

        if (applyCategory && filter.CategoryId is long categoryId)
        {
            query = query.Where(c => c.CategoryId == categoryId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            ArgumentNullException.ThrowIfNull(textSearch);
            query = textSearch.MatchTitleOrReference(query, filter.Q);
        }

        return query
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id);
    }

    public static PageResult<T> ToPage<T>(IReadOnlyList<T> items, int page, int totalItems)
    {
        var totalPages = totalItems == 0
            ? 0
            : (int)Math.Ceiling(totalItems / (double)PageSize);
        return new PageResult<T>(items, page, PageSize, totalItems, totalPages);
    }
}
