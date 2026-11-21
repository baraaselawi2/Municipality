using System;
using System.Collections.Generic;

namespace Municipality.SupportRequests;

/// <summary>
/// Visible when the caller sees the sending or the receiving side. Both id lists come from the
/// resolved scope; null means unconstrained.
/// </summary>
public record SupportRequestListFilter(
    IReadOnlyList<Guid>? ScopedOrganizationIds = null,
    Guid? IssueId = null,
    Guid? FromOrganizationId = null,
    Guid? ToOrganizationId = null,
    SupportRequestStatus? Status = null,
    SupportRequestPriority? Priority = null);
