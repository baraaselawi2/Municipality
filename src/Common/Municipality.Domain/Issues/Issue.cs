using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Municipality.Issues;

/// <summary>
/// The core aggregate: a citizen's report, its triage, its team, its resolution attempts and the
/// workflow history around all of it. Every status change happens through one of the methods below,
/// never through a generic setter, so the machine documented in the requirements is the only way
/// an issue can move.
/// </summary>
public class Issue : FullAuditedAggregateRoot<Guid>
{
    public Guid CitizenId { get; private set; }

    public Guid MunicipalityId { get; private set; }

    public Guid? CurrentTeamId { get; private set; }

    public Guid CategoryId { get; private set; }

    public Guid SubCategoryId { get; private set; }

    public string TrackingNumber { get; private set; }

    public Location Location { get; private set; }

    /// <summary>
    /// What the citizen wrote about the report. Optional in the contract and stored as null when the
    /// form left it out, so "no description" has one representation rather than three.
    /// </summary>
    public string? Description { get; private set; }

    public IssuePriority? Priority { get; private set; }

    public IssueStatus Status { get; private set; }

    public DateTime? CompletedAt { get; private set; }

    public ICollection<IssueImage> Images { get; private set; }

    public ICollection<ResolutionAttempt> ResolutionAttempts { get; private set; }

    public ICollection<IssueTeamAssignment> TeamAssignments { get; private set; }

    public ICollection<IssueStatusHistory> StatusHistory { get; private set; }

    public ICollection<IssuePriorityHistory> PriorityHistory { get; private set; }

    protected Issue()
    {
        TrackingNumber = string.Empty;
        Location = null!;
        Images = new List<IssueImage>();
        ResolutionAttempts = new List<ResolutionAttempt>();
        TeamAssignments = new List<IssueTeamAssignment>();
        StatusHistory = new List<IssueStatusHistory>();
        PriorityHistory = new List<IssuePriorityHistory>();
    }

    public Issue(
        Guid id,
        Guid citizenId,
        Guid municipalityId,
        Guid categoryId,
        Guid subCategoryId,
        Location location,
        string? description,
        string trackingNumber,
        DateTime createdAt)
        : base(id)
    {
        CitizenId = citizenId;
        MunicipalityId = municipalityId;
        CategoryId = categoryId;
        SubCategoryId = subCategoryId;
        Location = location;
        Description = string.IsNullOrWhiteSpace(description) ? null : description;
        Check.Length(
            Description,
            nameof(description),
            IssueConsts.DescriptionMaxLength);
        TrackingNumber = Check.NotNullOrWhiteSpace(
            trackingNumber,
            nameof(trackingNumber),
            IssueConsts.TrackingNumberMaxLength);

        Status = IssueStatus.Pending;
        Images = new List<IssueImage>();
        ResolutionAttempts = new List<ResolutionAttempt>();
        TeamAssignments = new List<IssueTeamAssignment>();
        StatusHistory = new List<IssueStatusHistory>();
        PriorityHistory = new List<IssuePriorityHistory>();

        StatusHistory.Add(new IssueStatusHistory(
            Guid.NewGuid(), null, IssueStatus.Pending, citizenId, createdAt));
    }

    public ResolutionAttempt? OpenResolutionAttempt =>
        ResolutionAttempts.FirstOrDefault(x => x.IsOpen);

    public void AddImage(
        Guid id,
        string fileName,
        string contentType,
        long fileSize,
        string storageKey,
        DateTime now)
    {
        /* Original images are immutable once submitted; this is the only entry point and it is
         * used while the report is still being created. */
        if (Images.Count >= IssueConsts.MaxImageCount)
        {
            throw new UserFriendlyException(
                $"An issue accepts at most {IssueConsts.MaxImageCount} images.",
                MunicipalityDomainErrorCodes.IssueImageLimitExceeded);
        }

        Images.Add(new IssueImage(id, fileName, contentType, fileSize, storageKey, now));
    }

    public void SetPriority(IssuePriority priority, Guid changedBy, DateTime now)
    {
        EnsureNotCompleted();

        if (Priority == priority)
        {
            return;
        }

        PriorityHistory.Add(new IssuePriorityHistory(
            Guid.NewGuid(), Priority, priority, changedBy, now));

        Priority = priority;
    }

    public void AssignTeam(Guid teamId, Guid assignedBy, DateTime now)
    {
        EnsureNotCompleted();

        if (Status == IssueStatus.AwaitingVerification)
        {
            throw new UserFriendlyException(
                "An issue awaiting verification cannot change team.",
                MunicipalityDomainErrorCodes.IssueNotPendingForAssignment);
        }

        if (CurrentTeamId == teamId)
        {
            return;
        }

        ApplyTeam(teamId, assignedBy, now);
    }

    public void ReassignTeam(Guid teamId, Guid assignedBy, DateTime now)
    {
        if (Status != IssueStatus.InProgress)
        {
            throw new UserFriendlyException(
                "Only an in-progress issue can be reassigned.",
                MunicipalityDomainErrorCodes.IssueNotInProgressForReassignment);
        }

        if (CurrentTeamId == teamId)
        {
            return;
        }

        ApplyTeam(teamId, assignedBy, now);
    }

    public ResolutionAttempt SubmitResolution(
        Guid attemptId,
        Guid supervisorId,
        string description,
        DateTime now)
    {
        /* The open attempt is checked first because it names the real obstacle: while a resolution
         * sits with the verifier, the issue is legitimately out of InProgress and "not in progress"
         * would send the supervisor off to look for a status they cannot change. */
        if (OpenResolutionAttempt != null)
        {
            throw new UserFriendlyException(
                "This issue already has a resolution awaiting verification.",
                MunicipalityDomainErrorCodes.IssueResolutionAttemptOpen);
        }

        if (Status != IssueStatus.InProgress)
        {
            throw new UserFriendlyException(
                "Only an in-progress issue can receive a resolution.",
                MunicipalityDomainErrorCodes.IssueNotInProgressForResolution);
        }

        var attempt = new ResolutionAttempt(attemptId, supervisorId, description, now);
        ResolutionAttempts.Add(attempt);

        MoveTo(IssueStatus.AwaitingVerification, supervisorId, now, null);

        return attempt;
    }

    public ResolutionAttempt ApproveResolution(Guid attemptId, Guid verifiedBy, DateTime now)
    {
        var attempt = GetAwaitedAttempt(attemptId);

        attempt.Approve(now);
        CompletedAt = now;

        MoveTo(IssueStatus.Completed, verifiedBy, now, null);

        return attempt;
    }

    public ResolutionAttempt RejectResolution(
        Guid attemptId,
        Guid verifiedBy,
        string reason,
        DateTime now)
    {
        var attempt = GetAwaitedAttempt(attemptId);

        attempt.Reject(now, reason);

        MoveTo(IssueStatus.InProgress, verifiedBy, now, reason);

        return attempt;
    }

    private ResolutionAttempt GetAwaitedAttempt(Guid attemptId)
    {
        if (Status != IssueStatus.AwaitingVerification)
        {
            throw new UserFriendlyException(
                "This issue is not awaiting verification.",
                MunicipalityDomainErrorCodes.IssueNotAwaitingVerification);
        }

        var attempt = ResolutionAttempts.FirstOrDefault(x => x.Id == attemptId);

        if (attempt == null)
        {
            throw MunicipalityExceptions.NotFound();
        }

        if (!attempt.IsOpen)
        {
            throw new UserFriendlyException(
                "This resolution attempt has already been verified.",
                MunicipalityDomainErrorCodes.IssueResolutionAttemptOpen);
        }

        return attempt;
    }

    private void ApplyTeam(Guid teamId, Guid assignedBy, DateTime now)
    {
        foreach (var assignment in TeamAssignments.Where(x => x.IsCurrent))
        {
            assignment.End(now);
        }

        TeamAssignments.Add(new IssueTeamAssignment(Guid.NewGuid(), teamId, assignedBy, now));
        CurrentTeamId = teamId;

        if (Status != IssueStatus.InProgress)
        {
            MoveTo(IssueStatus.InProgress, assignedBy, now, null);
        }
    }

    private void MoveTo(IssueStatus to, Guid? changedBy, DateTime now, string? reason)
    {
        var from = Status;

        if (from == to)
        {
            return;
        }

        Status = to;
        StatusHistory.Add(new IssueStatusHistory(
            Guid.NewGuid(), from, to, changedBy, now, reason));
    }

    /// <summary>
    /// The one guard every workflow entry point uses: a completed issue is a record, not a task.
    /// </summary>
    public void EnsureNotCompleted()
    {
        if (Status == IssueStatus.Completed)
        {
            throw new UserFriendlyException(
                "A completed issue cannot be changed.",
                MunicipalityDomainErrorCodes.IssueCompleted);
        }
    }
}
