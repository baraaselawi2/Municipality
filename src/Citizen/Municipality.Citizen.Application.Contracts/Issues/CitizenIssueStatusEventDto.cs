using System;
using Municipality.Issues;

namespace Municipality.Citizen.Issues;

public class CitizenIssueStatusEventDto
{
    public IssueStatus Status { get; set; }

    public DateTime ChangedAt { get; set; }
}
