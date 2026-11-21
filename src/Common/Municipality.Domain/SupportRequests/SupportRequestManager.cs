using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Municipality.Events;
using Municipality.Issues;
using Municipality.Organizations;

namespace Municipality.SupportRequests;

public class SupportRequestManager : DomainService
{
    private readonly ISupportRequestRepository _supportRequestRepository;
    private readonly IIssueRepository _issueRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly ILocalEventBus _localEventBus;
    private readonly IClock _clock;

    public SupportRequestManager(
        ISupportRequestRepository supportRequestRepository,
        IIssueRepository issueRepository,
        IOrganizationRepository organizationRepository,
        IGuidGenerator guidGenerator,
        ILocalEventBus localEventBus,
        IClock clock)
    {
        _supportRequestRepository = supportRequestRepository;
        _issueRepository = issueRepository;
        _organizationRepository = organizationRepository;
        _guidGenerator = guidGenerator;
        _localEventBus = localEventBus;
        _clock = clock;
    }

    /// <summary>
    /// The destination is always the sender's parent: the hierarchy routes the request, the
    /// client never names a target.
    /// </summary>
    public virtual async Task<SupportRequest> CreateAsync(
        Guid issueId,
        Guid fromOrganizationId,
        SupportRequestPriority priority,
        string reason,
        string requestedSupport,
        Guid createdByUserId,
        CancellationToken cancellationToken = default)
    {
        var issue = await _issueRepository.FindAsync(issueId, cancellationToken: cancellationToken)
                    ?? throw MunicipalityExceptions.NotFound();

        if (issue.Status == IssueStatus.Completed)
        {
            throw new UserFriendlyException(
                "A completed issue cannot raise a support request.",
                MunicipalityDomainErrorCodes.SupportRequestCompletedIssue);
        }

        var from = await _organizationRepository
            .FindAsync(fromOrganizationId, cancellationToken: cancellationToken)
            ?? throw MunicipalityExceptions.NotFound();

        if (from.ParentOrganizationId == null)
        {
            throw new UserFriendlyException(
                "This organization has no parent to ask for support.",
                MunicipalityDomainErrorCodes.SupportRequestParentMismatch);
        }

        var open = await _supportRequestRepository
            .FindOpenAsync(issue.Id, from.Id, cancellationToken);

        if (open != null)
        {
            throw new UserFriendlyException(
                "There is already an open support request for this issue from this organization.",
                MunicipalityDomainErrorCodes.SupportRequestAlreadyOpen);
        }

        var request = new SupportRequest(
            _guidGenerator.Create(),
            issue.Id,
            from.Id,
            from.ParentOrganizationId.Value,
            priority,
            reason,
            requestedSupport,
            createdByUserId);

        await _supportRequestRepository.InsertAsync(request, autoSave: true, cancellationToken);

        await _localEventBus.PublishAsync(new SupportRequestCreatedEvent(
            request.Id,
            issue.Id,
            issue.TrackingNumber,
            request.FromOrganizationId,
            request.ToOrganizationId,
            _clock.Now));

        return request;
    }

    public virtual async Task<SupportRequest> AcceptAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var request = await GetAsync(id, cancellationToken);

        request.Accept(_clock.Now);

        await _supportRequestRepository.UpdateAsync(request, autoSave: true, cancellationToken);

        await PublishRespondedAsync(request);

        return request;
    }

    public virtual async Task<SupportRequest> RejectAsync(
        Guid id,
        string outcome,
        CancellationToken cancellationToken = default)
    {
        var request = await GetAsync(id, cancellationToken);

        request.Reject(outcome, _clock.Now);

        await _supportRequestRepository.UpdateAsync(request, autoSave: true, cancellationToken);

        await PublishRespondedAsync(request);

        return request;
    }

    public virtual async Task<SupportRequest> FulfillAsync(
        Guid id,
        string outcome,
        CancellationToken cancellationToken = default)
    {
        var request = await GetAsync(id, cancellationToken);

        request.Fulfill(outcome, _clock.Now);

        await _supportRequestRepository.UpdateAsync(request, autoSave: true, cancellationToken);

        await PublishRespondedAsync(request);

        return request;
    }

    private async Task<SupportRequest> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _supportRequestRepository.FindAsync(id, cancellationToken: cancellationToken)
               ?? throw MunicipalityExceptions.NotFound();
    }

    private async Task PublishRespondedAsync(SupportRequest request)
    {
        var issue = await _issueRepository.FindAsync(request.IssueId);

        await _localEventBus.PublishAsync(new SupportRequestRespondedEvent(
            request.Id,
            request.IssueId,
            issue?.TrackingNumber ?? string.Empty,
            request.FromOrganizationId,
            request.ToOrganizationId,
            request.Status,
            _clock.Now));
    }
}
