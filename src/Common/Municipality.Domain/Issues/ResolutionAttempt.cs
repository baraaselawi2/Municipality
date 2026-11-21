using System;
using System.Collections.Generic;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Municipality.Issues;

public class ResolutionAttempt : Entity<Guid>
{
    public Guid SubmittedBySupervisorId { get; private set; }

    public string Description { get; private set; }

    public ResolutionAttemptStatus Status { get; private set; }

    public DateTime SubmittedAt { get; private set; }

    public DateTime? VerifiedAt { get; private set; }

    public string? RejectionReason { get; private set; }

    public ICollection<ResolutionAttachment> Attachments { get; private set; }

    public bool IsOpen => Status == ResolutionAttemptStatus.Submitted;

    protected ResolutionAttempt()
    {
        Description = string.Empty;
        Attachments = new List<ResolutionAttachment>();
    }

    public ResolutionAttempt(
        Guid id,
        Guid submittedBySupervisorId,
        string description,
        DateTime submittedAt)
        : base(id)
    {
        SubmittedBySupervisorId = submittedBySupervisorId;
        Description = Check.NotNullOrWhiteSpace(
            description,
            nameof(description),
            IssueConsts.DescriptionMaxLength);
        SubmittedAt = submittedAt;
        Status = ResolutionAttemptStatus.Submitted;
        Attachments = new List<ResolutionAttachment>();
    }

    public void Approve(DateTime verifiedAt)
    {
        EnsureOpen();
        Status = ResolutionAttemptStatus.Approved;
        VerifiedAt = verifiedAt;
    }

    public void Reject(DateTime verifiedAt, string reason)
    {
        EnsureOpen();
        Status = ResolutionAttemptStatus.Rejected;
        VerifiedAt = verifiedAt;
        RejectionReason = Check.NotNullOrWhiteSpace(
            reason,
            nameof(reason),
            IssueConsts.RejectionReasonMaxLength);
    }

    public void AddAttachment(ResolutionAttachment attachment)
    {
        if (Attachments.Count >= IssueConsts.MaxResolutionAttachmentCount)
        {
            throw new UserFriendlyException(
                $"A resolution accepts at most {IssueConsts.MaxResolutionAttachmentCount} attachments.",
                MunicipalityDomainErrorCodes.IssueImageLimitExceeded);
        }

        Attachments.Add(attachment);
    }

    private void EnsureOpen()
    {
        if (!IsOpen)
        {
            throw new UserFriendlyException(
                "This resolution attempt has already been verified.",
                MunicipalityDomainErrorCodes.IssueResolutionAttemptOpen);
        }
    }
}
