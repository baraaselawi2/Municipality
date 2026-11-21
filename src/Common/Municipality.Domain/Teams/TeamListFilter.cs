using System;
using System.Collections.Generic;

namespace Municipality.Teams;

/// <summary>
/// A null <see cref="ScopedTeamIds"/> means the caller is unscoped; an empty list means the caller
/// may see nothing.
/// </summary>
public record TeamListFilter(
    IReadOnlyList<Guid>? ScopedTeamIds,
    Guid? MunicipalityId = null,
    string? Name = null,
    bool? IsActive = null);
