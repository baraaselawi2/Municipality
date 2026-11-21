using System;
using System.Collections.Generic;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

public class IssueDto
{
    public Guid Id { get; set; }

    public string TrackingNumber { get; set; } = string.Empty;

    public Guid CitizenId { get; set; }

    public Guid MunicipalityId { get; set; }

    public Guid? CurrentTeamId { get; set; }

    public Guid CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public Guid SubCategoryId { get; set; }

    public string? SubCategoryName { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string? Address { get; set; }

    /// <summary>
    /// The citizen's own text for the report. Null for issues filed before the field existed.
    /// </summary>
    public string? Description { get; set; }

    public IssuePriority? Priority { get; set; }

    public IssueStatus Status { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime CreationTime { get; set; }

    public List<IssueImageDto> Images { get; set; } = new();

    public Guid? OpenResolutionAttemptId { get; set; }
}
