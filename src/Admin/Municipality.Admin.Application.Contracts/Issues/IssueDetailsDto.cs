using System.Collections.Generic;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class IssueDetailsDto : IssueDto
{
    public List<ResolutionAttemptDto> ResolutionAttempts { get; set; } = new();

    public List<IssueTeamAssignmentDto> TeamAssignments { get; set; } = new();

    public List<IssueStatusHistoryDto> StatusHistory { get; set; } = new();

    public List<IssuePriorityHistoryDto> PriorityHistory { get; set; } = new();
}
