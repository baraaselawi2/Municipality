using System;
using System.Collections.Generic;

namespace Municipality.Organizations;

/// <summary>
/// A null <see cref="ScopedOrganizationIds"/> means the caller is unscoped; an empty list means the
/// caller may see nothing.
/// </summary>
public record OrganizationListFilter(
    IReadOnlyList<Guid>? ScopedOrganizationIds,
    OrganizationType? Type = null,
    Guid? ParentOrganizationId = null,
    string? Name = null,
    bool? IsActive = null);
