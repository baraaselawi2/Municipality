using System;
using Municipality.Issues;

namespace Municipality.Citizen.Issues;

public class CitizenIssueImageDto
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }
}
