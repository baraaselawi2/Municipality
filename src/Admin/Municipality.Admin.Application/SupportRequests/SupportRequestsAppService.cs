using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Municipality.Admin.Authorization;
using Municipality.Admin.Permissions;
using Municipality.Issues;
using Municipality.Organizations;
using Municipality.SupportRequests;
using Volo.Abp.Application.Dtos;

namespace Municipality.Admin.SupportRequests;

public class SupportRequestsAppService : MunicipalityAdminAppService, ISupportRequestsAppService
{
    private readonly SupportRequestManager _supportRequestManager;
    private readonly ISupportRequestRepository _supportRequestRepository;
    private readonly IOrganizationRepository _organizationRepository;
    private readonly IIssueRepository _issueRepository;
    private readonly IUserOrganizationAssignmentRepository _assignmentRepository;
    private readonly ICurrentUserScope _currentUserScope;

    public SupportRequestsAppService(
        SupportRequestManager supportRequestManager,
        ISupportRequestRepository supportRequestRepository,
        IOrganizationRepository organizationRepository,
        IIssueRepository issueRepository,
        IUserOrganizationAssignmentRepository assignmentRepository,
        ICurrentUserScope currentUserScope)
    {
        _supportRequestManager = supportRequestManager;
        _supportRequestRepository = supportRequestRepository;
        _organizationRepository = organizationRepository;
        _issueRepository = issueRepository;
        _assignmentRepository = assignmentRepository;
        _currentUserScope = currentUserScope;
    }

    [Authorize(MunicipalityAdminPermissions.SupportRequests.View)]
    public async Task<PagedResultDto<SupportRequestDto>> GetListAsync(GetSupportRequestsInput input)
    {
        var scope = await _currentUserScope.ResolveAsync();

        var filter = new SupportRequestListFilter(
            ScopedOrganizationIds: scope.IsGlobal ? null : scope.OrganizationIds,
            IssueId: input.IssueId,
            FromOrganizationId: input.FromOrganizationId,
            ToOrganizationId: input.ToOrganizationId,
            Status: input.Status,
            Priority: input.Priority);

        var totalCount = await _supportRequestRepository.GetCountAsync(filter);
        var requests = await _supportRequestRepository.GetPagedListAsync(
            filter,
            input.MaxResultCount,
            input.SkipCount);

        return new PagedResultDto<SupportRequestDto>(totalCount, await MapAsync(requests));
    }

    [Authorize(MunicipalityAdminPermissions.SupportRequests.View)]
    public async Task<SupportRequestDto> GetAsync(Guid id)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var request = await GetRequestAsync(id);

        EnsureVisible(request, scope);

        return (await MapAsync(new List<SupportRequest> { request })).First();
    }

    /// <summary>
    /// The sender is whoever is asking, never a client-supplied organization id: the caller's own
    /// binding names them, and the parent in the hierarchy receives the request.
    /// </summary>
    [Authorize(MunicipalityAdminPermissions.SupportRequests.Create)]
    public async Task<SupportRequestDto> CreateAsync(CreateSupportRequestDto input)
    {
        var assignment = await _assignmentRepository.FindCurrentByUserIdAsync(CurrentUserId())
                         ?? throw MunicipalityExceptions.NotFound();

        var created = await _supportRequestManager.CreateAsync(
            input.IssueId,
            assignment.OrganizationId,
            input.Priority,
            input.Reason,
            input.RequestedSupport,
            CurrentUserId());

        return (await MapAsync(new List<SupportRequest> { created })).First();
    }

    [Authorize(MunicipalityAdminPermissions.SupportRequests.Accept)]
    public async Task<SupportRequestDto> AcceptAsync(Guid id)
    {
        await EnsureResponderAsync(id);

        return (await MapAsync(new List<SupportRequest>
            { await _supportRequestManager.AcceptAsync(id) })).First();
    }

    [Authorize(MunicipalityAdminPermissions.SupportRequests.Reject)]
    public async Task<SupportRequestDto> RejectAsync(Guid id, RespondSupportRequestDto input)
    {
        await EnsureResponderAsync(id);

        return (await MapAsync(new List<SupportRequest>
            { await _supportRequestManager.RejectAsync(id, input.Outcome) })).First();
    }

    [Authorize(MunicipalityAdminPermissions.SupportRequests.Fulfill)]
    public async Task<SupportRequestDto> FulfillAsync(Guid id, RespondSupportRequestDto input)
    {
        await EnsureResponderAsync(id);

        return (await MapAsync(new List<SupportRequest>
            { await _supportRequestManager.FulfillAsync(id, input.Outcome) })).First();
    }

    private Guid CurrentUserId()
    {
        return CurrentUser.Id!.Value;
    }

    private async Task<SupportRequest> GetRequestAsync(Guid id)
    {
        return await _supportRequestRepository.FindAsync(id)
               ?? throw MunicipalityExceptions.NotFound();
    }

    /// <summary>
    /// Only the organization the request was addressed to answers it, so a caller bound elsewhere in
    /// the same branch cannot respond on its behalf. Global principals may, as supervisors of the whole tree.
    /// </summary>
    private async Task EnsureResponderAsync(Guid id)
    {
        var scope = await _currentUserScope.ResolveAsync();
        var request = await GetRequestAsync(id);

        EnsureVisible(request, scope);

        if (scope.IsGlobal)
        {
            return;
        }

        var assignment = await _assignmentRepository.FindCurrentByUserIdAsync(CurrentUserId());

        if (assignment?.OrganizationId != request.ToOrganizationId &&
            !scope.OrganizationIds.Contains(request.ToOrganizationId))
        {
            throw MunicipalityExceptions.NotFound();
        }
    }

    private static void EnsureVisible(SupportRequest request, UserScope scope)
    {
        if (scope.IsGlobal ||
            scope.OrganizationIds.Contains(request.FromOrganizationId) ||
            scope.OrganizationIds.Contains(request.ToOrganizationId))
        {
            return;
        }

        throw MunicipalityExceptions.NotFound();
    }

    private async Task<List<SupportRequestDto>> MapAsync(List<SupportRequest> requests)
    {
        if (requests.Count == 0)
        {
            return new List<SupportRequestDto>();
        }

        var organizationIds = requests
            .SelectMany(x => new[] { x.FromOrganizationId, x.ToOrganizationId })
            .Distinct()
            .ToList();

        var organizationNames = (await _organizationRepository.GetListAsync(x => organizationIds.Contains(x.Id)))
            .ToDictionary(x => x.Id, x => x.Name);

        var issueIds = requests.Select(x => x.IssueId).Distinct().ToList();

        var trackingNumbers = (await _issueRepository.GetListAsync(x => issueIds.Contains(x.Id)))
            .ToDictionary(x => x.Id, x => x.TrackingNumber);

        return requests.Select(request => new SupportRequestDto
        {
            Id = request.Id,
            IssueId = request.IssueId,
            IssueTrackingNumber = trackingNumbers.GetValueOrDefault(request.IssueId),
            FromOrganizationId = request.FromOrganizationId,
            FromOrganizationName = organizationNames.GetValueOrDefault(request.FromOrganizationId),
            ToOrganizationId = request.ToOrganizationId,
            ToOrganizationName = organizationNames.GetValueOrDefault(request.ToOrganizationId),
            Priority = request.Priority,
            Status = request.Status,
            Reason = request.Reason,
            RequestedSupport = request.RequestedSupport,
            Outcome = request.Outcome,
            CreatedByUserId = request.CreatedByUserId,
            CreationTime = request.CreationTime,
            RespondedAt = request.RespondedAt
        }).ToList();
    }
}
