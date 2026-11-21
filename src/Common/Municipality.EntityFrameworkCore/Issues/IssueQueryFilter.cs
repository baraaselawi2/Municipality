using System.Linq;
using Municipality.Issues;

namespace Municipality.EntityFrameworkCore.Issues;

/// <summary>
/// The one place the issue list predicate and the fixed list order are written. Keeping the predicate
/// in a single expression is what lets a read model be scoped exactly as wide as the query it replaced
/// and no wider — the guarantee lives here, not in a copy someone has to remember to update.
/// </summary>
internal static class IssueQueryFilter
{
    /* The default order the requirements fix: priority (most urgent first, untriaged last), then the
     * oldest report, with the id keeping the order stable. */
    internal static IQueryable<Issue> ApplyDefaultOrder(IQueryable<Issue> query)
    {
        return query
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.CreationTime)
            .ThenBy(x => x.Id);
    }

    internal static IQueryable<Issue> Apply(IQueryable<Issue> query, IssueListFilter filter)
    {
        return query
            .WhereIf(filter.ScopedMunicipalityIds != null,
                x => filter.ScopedMunicipalityIds!.Contains(x.MunicipalityId))
            .WhereIf(filter.ScopedTeamIds != null,
                x => x.CurrentTeamId != null && filter.ScopedTeamIds!.Contains(x.CurrentTeamId.Value))
            .WhereIf(filter.CitizenId.HasValue, x => x.CitizenId == filter.CitizenId!.Value)
            .WhereIf(filter.Status.HasValue, x => x.Status == filter.Status!.Value)
            .WhereIf(filter.Priority.HasValue, x => x.Priority == filter.Priority!.Value)
            .WhereIf(filter.CategoryId.HasValue, x => x.CategoryId == filter.CategoryId!.Value)
            .WhereIf(filter.SubCategoryId.HasValue,
                x => x.SubCategoryId == filter.SubCategoryId!.Value)
            .WhereIf(filter.TeamId.HasValue, x => x.CurrentTeamId == filter.TeamId!.Value)
            .WhereIf(filter.MunicipalityId.HasValue,
                x => x.MunicipalityId == filter.MunicipalityId!.Value)
            .WhereIf(!string.IsNullOrWhiteSpace(filter.Keyword),
                x => x.TrackingNumber.Contains(filter.Keyword!))
            .WhereIf(filter.CreatedFrom.HasValue, x => x.CreationTime >= filter.CreatedFrom!.Value)
            .WhereIf(filter.CreatedTo.HasValue, x => x.CreationTime <= filter.CreatedTo!.Value)
            .WhereIf(filter.HasOpenResolutionAttempt.HasValue,
                x => x.ResolutionAttempts.Any(a => a.Status == ResolutionAttemptStatus.Submitted)
                     == filter.HasOpenResolutionAttempt!.Value);
    }
}
