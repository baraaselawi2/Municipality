using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Municipality.Organizations;
using Municipality.Teams;
using Volo.Abp.DependencyInjection;

namespace Municipality.Notifications;

/// <summary>
/// Who is told about something. Recipients are always read from the current assignment tables, never
/// from the request, so a caller cannot direct a notification at someone else's users.
/// </summary>
public class NotificationRecipientResolver : ITransientDependency
{
    private readonly IUserOrganizationAssignmentRepository _userOrganizationAssignmentRepository;
    private readonly IEmployeeTeamAssignmentRepository _employeeTeamAssignmentRepository;
    private readonly ISupervisorTeamAssignmentRepository _supervisorTeamAssignmentRepository;

    public NotificationRecipientResolver(
        IUserOrganizationAssignmentRepository userOrganizationAssignmentRepository,
        IEmployeeTeamAssignmentRepository employeeTeamAssignmentRepository,
        ISupervisorTeamAssignmentRepository supervisorTeamAssignmentRepository)
    {
        _userOrganizationAssignmentRepository = userOrganizationAssignmentRepository;
        _employeeTeamAssignmentRepository = employeeTeamAssignmentRepository;
        _supervisorTeamAssignmentRepository = supervisorTeamAssignmentRepository;
    }

    public async Task<List<Guid>> ForOrganizationAsync(Guid organizationId)
    {
        return (await _userOrganizationAssignmentRepository
                .GetCurrentListByOrganizationIdAsync(organizationId))
            .Select(x => x.UserId)
            .Distinct()
            .ToList();
    }

    public async Task<List<Guid>> ForTeamAsync(Guid teamId)
    {
        var userIds = (await _employeeTeamAssignmentRepository
                .GetCurrentListByTeamIdAsync(teamId, 0, int.MaxValue))
            .Select(x => x.EmployeeId)
            .ToList();

        var supervisor = await SupervisorOfTeamAsync(teamId);

        if (supervisor != null)
        {
            userIds.Add(supervisor.Value);
        }

        return userIds.Distinct().ToList();
    }

    public async Task<Guid?> SupervisorOfTeamAsync(Guid teamId)
    {
        var supervisor = await _supervisorTeamAssignmentRepository.FindCurrentByTeamIdAsync(teamId);

        return supervisor?.SupervisorId;
    }
}
