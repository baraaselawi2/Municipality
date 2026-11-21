using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Categories;
using Municipality.Issues;
using Municipality.Organizations;
using Municipality.SupportRequests;
using Municipality.Teams;

namespace Municipality.Admin.Reports;

/// <summary>
/// Dashboards aggregate over the whole scope at once. The grouping runs in memory so the counts can
/// carry the names the reader charts against; the scope filter and the column list are applied in SQL,
/// so a report reads the tallies rather than every issue's history.
/// </summary>
public class ReportsAppService : MunicipalityAdminAppService, IReportsAppService
{
    private const string UnsetPriorityKey = "Unset";
    private const string UnassignedTeamKey = "Unassigned";

    private readonly IIssueQueryStore _issueQueryStore;
    private readonly ISupportRequestRepository _supportRequestRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITeamRepository _teamRepository;
    private readonly IOrganizationQueryStore _organizationQueryStore;
    private readonly ICurrentUserScope _currentUserScope;

    public ReportsAppService(
        IIssueQueryStore issueQueryStore,
        ISupportRequestRepository supportRequestRepository,
        ICategoryRepository categoryRepository,
        ITeamRepository teamRepository,
        IOrganizationQueryStore organizationQueryStore,
        ICurrentUserScope currentUserScope)
    {
        _issueQueryStore = issueQueryStore;
        _supportRequestRepository = supportRequestRepository;
        _categoryRepository = categoryRepository;
        _teamRepository = teamRepository;
        _organizationQueryStore = organizationQueryStore;
        _currentUserScope = currentUserScope;
    }

    [Authorize(MunicipalityAdminPermissions.Reports.View)]
    public async Task<IssueSummaryDto> GetIssueSummaryAsync(GetReportInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        var filter = new IssueListFilter(
            ScopedMunicipalityIds: scope.IsGlobal || scope.IsTeamScoped ? null : scope.MunicipalityIds,
            ScopedTeamIds: scope.IsTeamScoped ? scope.TeamIds : null,
            MunicipalityId: input.MunicipalityId,
            TeamId: input.TeamId,
            CreatedFrom: input.CreatedFrom,
            CreatedTo: input.CreatedTo);

        var issues = await _issueQueryStore.GetIssueReportRowsAsync(filter);
        var attempts = await _issueQueryStore.GetResolutionAttemptReportRowsAsync(filter);

        /* Chart labels are fetched for the ids the scoped rows reference, the same way the list
         * endpoints resolve names; a report over an empty scope loads no name tables either. */
        var categoryIds = issues.Select(x => x.CategoryId).Distinct().ToList();
        var teamIds = issues
            .Where(x => x.CurrentTeamId.HasValue)
            .Select(x => x.CurrentTeamId!.Value)
            .Distinct()
            .ToList();
        var municipalityIds = issues.Select(x => x.MunicipalityId).Distinct().ToList();

        var categoryNames = (await _categoryRepository.GetListAsync(x => categoryIds.Contains(x.Id)))
            .ToDictionary(x => x.Id, x => x.Name);

        var teamNames = (await _teamRepository.GetListAsync(x => teamIds.Contains(x.Id)))
            .ToDictionary(x => x.Id, x => x.Name);

        var municipalityNames = (await _organizationQueryStore.GetListRowsAsync(municipalityIds))
            .ToDictionary(x => x.Id, x => x.Name);

        var completed = issues.Where(x => x.CompletedAt != null).ToList();
        var verified = attempts.Where(x => x.VerifiedAt != null).ToList();

        return new IssueSummaryDto
        {
            Total = issues.Count,
            ByStatus = Tally(
                issues.Select(x => (x.Status.ToString(), x.Status.ToString())).ToList(),
                Enum.GetValues<IssueStatus>().Select(x => (x.ToString(), x.ToString())).ToList()),
            ByPriority = Tally(
                issues.Select(x => x.Priority.HasValue
                    ? (x.Priority.Value.ToString(), x.Priority.Value.ToString())
                    : (UnsetPriorityKey, UnsetPriorityKey)).ToList(),
                Enum.GetValues<IssuePriority>().Select(x => (x.ToString(), x.ToString())).ToList()),
            ByCategory = Tally(issues.Select(x => Labelled(x.CategoryId, categoryNames)).ToList()),
            ByTeam = Tally(issues
                .Select(x => x.CurrentTeamId.HasValue
                    ? Labelled(x.CurrentTeamId.Value, teamNames)
                    : (UnassignedTeamKey, UnassignedTeamKey))
                .ToList()),
            ByMunicipality = Tally(issues.Select(x => Labelled(x.MunicipalityId, municipalityNames)).ToList()),
            Open = issues.Count(x => x.Status != IssueStatus.Completed),
            Completed = issues.Count(x => x.Status == IssueStatus.Completed),
            AwaitingVerification = issues.Count(x => x.Status == IssueStatus.AwaitingVerification),
            RejectedResolutions = attempts.Count(x => x.Status == ResolutionAttemptStatus.Rejected),
            AverageProcessingMinutes = Average(
                completed.Select(x => (x.CompletedAt!.Value - x.CreationTime).TotalMinutes)),
            AverageVerificationMinutes = Average(
                verified.Select(x => (x.VerifiedAt!.Value - x.SubmittedAt).TotalMinutes))
        };
    }

    [Authorize(MunicipalityAdminPermissions.Reports.View)]
    public async Task<SupportRequestSummaryDto> GetSupportRequestSummaryAsync(GetReportInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        /* Both ends of the ladder are organizations, so the report input's two ids filter them
         * directly; a team has no place in a support request. */
        var filter = new SupportRequestListFilter(
            ScopedOrganizationIds: scope.IsGlobal ? null : scope.OrganizationIds,
            FromOrganizationId: input.MunicipalityId,
            ToOrganizationId: input.TeamId);

        var requests = await _supportRequestRepository.GetListAsync(filter);

        var organizationIds = requests
            .SelectMany(x => new[] { x.FromOrganizationId, x.ToOrganizationId })
            .Distinct()
            .ToList();

        var organizationNames = (await _organizationQueryStore.GetListRowsAsync(organizationIds))
            .ToDictionary(x => x.Id, x => x.Name);

        return new SupportRequestSummaryDto
        {
            Total = requests.Count,
            ByStatus = Tally(
                requests.Select(x => (x.Status.ToString(), x.Status.ToString())).ToList(),
                Enum.GetValues<SupportRequestStatus>().Select(x => (x.ToString(), x.ToString())).ToList()),
            ByPriority = Tally(
                requests.Select(x => (x.Priority.ToString(), x.Priority.ToString())).ToList(),
                Enum.GetValues<SupportRequestPriority>().Select(x => (x.ToString(), x.ToString())).ToList()),
            ByFromOrganization = Tally(
                requests.Select(x => Labelled(x.FromOrganizationId, organizationNames)).ToList()),
            ByToOrganization = Tally(
                requests.Select(x => Labelled(x.ToOrganizationId, organizationNames)).ToList())
        };
    }

    private static (string Key, string Label) Labelled(Guid id, IReadOnlyDictionary<Guid, string> names)
    {
        var key = id.ToString();

        return (key, names.GetValueOrDefault(id, key));
    }

    /// <summary>
    /// Counts by key, keeping the caller's universe of zero rows so a chart always shows every status
    /// even when nothing sits in it.
    /// </summary>
    private static List<LabeledCountDto> Tally(
        IReadOnlyCollection<(string Key, string Label)> rows,
        IReadOnlyCollection<(string Key, string Label)>? universe = null)
    {
        var grouped = rows
            .GroupBy(x => x.Key)
            .ToDictionary(g => g.Key, g => (Label: g.First().Label, Count: (long)g.Count()));

        var result = grouped
            .Select(x => new LabeledCountDto { Key = x.Key, Label = x.Value.Label, Count = x.Value.Count })
            .ToList();

        foreach (var entry in universe ?? Array.Empty<(string, string)>())
        {
            if (!grouped.ContainsKey(entry.Key))
            {
                result.Add(new LabeledCountDto { Key = entry.Key, Label = entry.Label, Count = 0 });
            }
        }

        return result
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.Label, StringComparer.Ordinal)
            .ToList();
    }

    private static double? Average(IEnumerable<double> values)
    {
        var list = values.ToList();

        return list.Count == 0 ? null : Math.Round(list.Average(), 1);
    }
}
