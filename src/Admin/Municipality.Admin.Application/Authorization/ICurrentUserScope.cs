using System;
using System.Threading;
using System.Threading.Tasks;
using Municipality.Teams;

namespace Municipality.Admin.Authorization;

/// <summary>
/// The server-side answer to "which records may this principal act on". It is derived only from
/// the authenticated user's assignments, never from a value the client sent.
/// </summary>
public interface ICurrentUserScope
{
    Task<UserScope> ResolveAsync(CancellationToken cancellationToken = default);

    Task EnsureOrganizationInScopeAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default);

    Task EnsureMunicipalityInScopeAsync(
        Guid municipalityId,
        CancellationToken cancellationToken = default);

    Task<Team> GetTeamInScopeAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    Task EnsureTeamInScopeAsync(
        Guid teamId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Used by writes that name another user (team membership, supervisor assignment, transfer).
    /// </summary>
    Task EnsureUserInScopeAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The gate for binding a user to an organization. A user who already belongs somewhere must be
    /// visible to the caller; a user with no binding at all may be claimed, because otherwise nobody
    /// could ever assign the first account of a municipality.
    /// </summary>
    Task EnsureUserAssignableAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
