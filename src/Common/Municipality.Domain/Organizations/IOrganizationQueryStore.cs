using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Municipality.Organizations;

/// <summary>
/// The read side of the organization table. It answers the questions the endpoints and the scope
/// resolver actually ask, with only the columns those answers need, and never tracks what it returns.
///
/// This is not a repository: nothing here can be saved, and a row that came out of it must not be
/// handed to <see cref="OrganizationManager"/>. Reads take projections, writes take aggregates — the
/// hierarchy rules, the parent checks and the boundary invariants all need the entity, so they stay on
/// the aggregate side of the line.
/// </summary>
public interface IOrganizationQueryStore
{
    /// <summary>The same predicate set and the same fixed order the paged endpoint uses.</summary>
    Task<long> GetCountAsync(
        OrganizationListFilter filter,
        CancellationToken cancellationToken = default);

    Task<List<OrganizationListRow>> GetListAsync(
        OrganizationListFilter filter,
        int maxResultCount,
        int skipCount,
        CancellationToken cancellationToken = default);

    Task<OrganizationListRow?> GetListRowAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The listed shape of these ids, for the caller that has the ids already and only wants the names
    /// and the boundary flag to label them with. Ids outside the caller's scope simply are not in the
    /// hierarchy they were given, so nothing here decides visibility.
    /// </summary>
    Task<List<OrganizationListRow>> GetListRowsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default);

    Task<OrganizationScopeRow?> GetScopeRowAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<List<OrganizationScopeRow>> GetScopeRowsAsync(
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every organization below the given one, at any depth. Deactivated nodes are included:
    /// visibility must not depend on IsActive.
    /// </summary>
    Task<List<OrganizationScopeRow>> GetDescendantScopeRowsAsync(
        Guid ancestorId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The active municipalities whose stored envelope intersects the given box, excluding the one
    /// being edited. The exact geometry test still runs in memory on these rows; the box is what keeps
    /// that list to the neighbors a new polygon could possibly touch.
    /// </summary>
    Task<List<OrganizationBoundaryRow>> GetOverlappingBoundaryRowsAsync(
        BoundaryEnvelope envelope,
        Guid? selfOrganizationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The municipalities whose stored envelope contains the point, in no particular order. The exact
    /// polygon test still runs on these rows in memory.
    /// </summary>
    Task<List<OrganizationBoundaryRow>> GetBoundaryCandidatesAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}
