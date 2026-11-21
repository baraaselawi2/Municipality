using System;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class IssueImageDto
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public DateTime CreationTime { get; set; }
}
