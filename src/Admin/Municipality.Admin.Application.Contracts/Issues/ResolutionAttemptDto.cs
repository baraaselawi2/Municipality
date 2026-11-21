using System;
using System.Collections.Generic;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class ResolutionAttemptDto
{
    public Guid Id { get; set; }

    public Guid SubmittedBySupervisorId { get; set; }

    public string Description { get; set; } = string.Empty;

    public ResolutionAttemptStatus Status { get; set; }

    public DateTime SubmittedAt { get; set; }

    public DateTime? VerifiedAt { get; set; }

    public string? RejectionReason { get; set; }

    public List<ResolutionAttachmentDto> Attachments { get; set; } = new();
}
