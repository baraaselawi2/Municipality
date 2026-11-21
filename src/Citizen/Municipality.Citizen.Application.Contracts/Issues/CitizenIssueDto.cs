using System;
using System.Collections.Generic;
using Municipality.Issues;

namespace Municipality.Citizen.Issues;

public class CitizenIssueDto
{
    public Guid Id { get; set; }

    public string TrackingNumber { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public Guid SubCategoryId { get; set; }

    public string? SubCategoryName { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string? Address { get; set; }

    /// <summary>
    /// What the citizen wrote when filing the report, when they wrote anything.
    /// </summary>
    public string? Description { get; set; }

    public IssueStatus Status { get; set; }

    public DateTime CreationTime { get; set; }

    public DateTime? CompletedAt { get; set; }

    public List<CitizenIssueImageDto> Images { get; set; } = new();

    /// <summary>
    /// What the municipality wrote back when it closed the report, when there is one.
    /// </summary>
    public string? ResolutionSummary { get; set; }
}
