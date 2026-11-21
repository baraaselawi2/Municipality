using System;

namespace Municipality.Issues;

/// <summary>
/// A stored file plus the three columns its visibility check needs. The storage key leaves the
/// database with this row and never reaches a DTO: the caller checks the scope fields, then reads the
/// blob. Without those fields a projection would have to load the whole aggregate to answer
/// "may this caller see this file", which is the check that keeps an out-of-scope id answering 404.
/// </summary>
public sealed record IssueFileReferenceRow
{
    public Guid Id { get; init; }

    public string StorageKey { get; init; } = string.Empty;

    public string FileName { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;

    public long FileSize { get; init; }

    public Guid IssueCitizenId { get; init; }

    public Guid IssueMunicipalityId { get; init; }

    public Guid? IssueCurrentTeamId { get; init; }
}
