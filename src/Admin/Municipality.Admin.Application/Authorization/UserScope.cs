using System;
using System.Collections.Generic;

namespace Municipality.Admin.Authorization;

/// <summary>
/// What the current principal may act on. <see cref="IsGlobal"/> true means no filter is applied;
/// otherwise the id lists are the complete allow-list and an empty list grants nothing.
/// <see cref="IsTeamScoped"/> marks the narrower of the two non-global views: the caller reaches
/// only the listed teams, not every team of the listed municipalities.
/// </summary>
public record UserScope(
    Guid UserId,
    bool IsGlobal,
    IReadOnlyList<Guid> OrganizationIds,
    IReadOnlyList<Guid> MunicipalityIds,
    IReadOnlyList<Guid> TeamIds,
    bool IsTeamScoped = false)
{
    public static UserScope Empty(Guid userId)
    {
        return new UserScope(
            userId,
            IsGlobal: false,
            Array.Empty<Guid>(),
            Array.Empty<Guid>(),
            Array.Empty<Guid>(),
            IsTeamScoped: true);
    }
}
