using System;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class IssuePriorityHistoryDto
{
    public IssuePriority? FromPriority { get; set; }

    public IssuePriority ToPriority { get; set; }

    public DateTime ChangedAt { get; set; }

    public Guid ChangedBy { get; set; }
}
