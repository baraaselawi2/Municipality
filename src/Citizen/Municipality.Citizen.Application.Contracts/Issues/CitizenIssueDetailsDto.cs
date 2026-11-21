using System.Collections.Generic;
using Municipality.Issues;

namespace Municipality.Citizen.Issues;

public class CitizenIssueDetailsDto : CitizenIssueDto
{
    public List<CitizenIssueStatusEventDto> Timeline { get; set; } = new();
}
