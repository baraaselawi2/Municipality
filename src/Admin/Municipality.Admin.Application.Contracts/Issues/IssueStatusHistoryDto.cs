using System;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class IssueStatusHistoryDto
{
    public IssueStatus? FromStatus { get; set; }

    public IssueStatus ToStatus { get; set; }

    public DateTime ChangedAt { get; set; }

    public Guid? ChangedBy { get; set; }

    public string? Reason { get; set; }
}
