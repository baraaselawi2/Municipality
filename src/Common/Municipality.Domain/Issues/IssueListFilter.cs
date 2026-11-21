using System;
using System.Collections.Generic;

namespace Municipality.Issues;

/// <summary>
/// A null id list means "not constrained by that dimension"; an empty list means "sees nothing".
/// The lists always come from the resolved caller scope, never from the request.
/// </summary>
public record IssueListFilter(
    IReadOnlyList<Guid>? ScopedMunicipalityIds = null,
    IReadOnlyList<Guid>? ScopedTeamIds = null,
    Guid? CitizenId = null,
    IssueStatus? Status = null,
    IssuePriority? Priority = null,
    Guid? CategoryId = null,
    Guid? SubCategoryId = null,
    Guid? TeamId = null,
    Guid? MunicipalityId = null,
    string? Keyword = null,
    DateTime? CreatedFrom = null,
    DateTime? CreatedTo = null)
{
    /// <summary>
    /// Issues that currently hold an unresolved resolution attempt.
    /// </summary>
    public bool? HasOpenResolutionAttempt { get; init; }
}
