using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Municipality.SupportRequests;

/// <summary>
/// A request from one organization to its direct parent for help with an issue. It never moves the
/// issue: ownership stays with the municipality, and the request only asks the parent to act.
/// </summary>
public class SupportRequest : FullAuditedAggregateRoot<Guid>
{
    public Guid IssueId { get; private set; }

    public Guid FromOrganizationId { get; private set; }

    public Guid ToOrganizationId { get; private set; }

    public SupportRequestPriority Priority { get; private set; }

    public SupportRequestStatus Status { get; private set; }

    /// <summary>
    /// Pending or Accepted: still waiting for an answer. Stored as its own column because a unique
    /// filtered index cannot hold an OR predicate, and one open request per issue and sender is the
    /// invariant the database has to arbitrate.
    /// </summary>
    public bool IsOpen { get; private set; }

    public string Reason { get; private set; }

    public string RequestedSupport { get; private set; }

    public string? Outcome { get; private set; }

    public DateTime? RespondedAt { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    protected SupportRequest()
    {
        Reason = string.Empty;
        RequestedSupport = string.Empty;
    }

    public SupportRequest(
        Guid id,
        Guid issueId,
        Guid fromOrganizationId,
        Guid toOrganizationId,
        SupportRequestPriority priority,
        string reason,
        string requestedSupport,
        Guid createdByUserId)
        : base(id)
    {
        IssueId = issueId;
        FromOrganizationId = fromOrganizationId;
        ToOrganizationId = toOrganizationId;
        Priority = priority;
        Status = SupportRequestStatus.Pending;
        IsOpen = true;
        CreatedByUserId = createdByUserId;

        Reason = Check.NotNullOrWhiteSpace(
            reason,
            nameof(reason),
            SupportRequestConsts.ReasonMaxLength);

        RequestedSupport = Check.NotNullOrWhiteSpace(
            requestedSupport,
            nameof(requestedSupport),
            SupportRequestConsts.RequestedSupportMaxLength);
    }

    public void Accept(DateTime now)
    {
        EnsurePending();
        Status = SupportRequestStatus.Accepted;
        RespondedAt = now;
    }

    public void Fulfill(string outcome, DateTime now)
    {
        if (Status != SupportRequestStatus.Accepted)
        {
            throw new UserFriendlyException(
                "Only an accepted support request can be fulfilled.",
                MunicipalityDomainErrorCodes.SupportRequestNotAccepted);
        }

        Status = SupportRequestStatus.Fulfilled;
        IsOpen = false;
        Outcome = Check.NotNullOrWhiteSpace(
            outcome,
            nameof(outcome),
            SupportRequestConsts.OutcomeMaxLength);
        RespondedAt = now;
    }

    public void Reject(string outcome, DateTime now)
    {
        EnsurePending();
        Status = SupportRequestStatus.Rejected;
        IsOpen = false;
        Outcome = Check.NotNullOrWhiteSpace(
            outcome,
            nameof(outcome),
            SupportRequestConsts.OutcomeMaxLength);
        RespondedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != SupportRequestStatus.Pending)
        {
            throw new UserFriendlyException(
                "This support request has already been answered.",
                MunicipalityDomainErrorCodes.SupportRequestNotPending);
        }
    }
}
