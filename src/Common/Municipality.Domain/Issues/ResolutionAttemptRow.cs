using System;
using System.Collections.Generic;

namespace Municipality.Issues;

/// <summary>A resolution attempt as a read model exposes it.</summary>
public sealed record ResolutionAttemptRow
{
    public Guid Id { get; init; }

    public Guid SubmittedBySupervisorId { get; init; }

    public string Description { get; init; } = string.Empty;

    public ResolutionAttemptStatus Status { get; init; }

    public DateTime SubmittedAt { get; init; }

    public DateTime? VerifiedAt { get; init; }

    public string? RejectionReason { get; init; }

    public List<ResolutionAttachmentRow> Attachments { get; init; } = new();
}
