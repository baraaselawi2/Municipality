using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Municipality.Issues;
using Volo.Abp.Content;

namespace Municipality.Citizen.Issues;

public class CreateIssueDto
{
    [Required]
    public Guid CategoryId { get; set; }

    [Required]
    public Guid SubCategoryId { get; set; }

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    [StringLength(IssueConsts.AddressMaxLength)]
    public string? Address { get; set; }

    /// <summary>
    /// Optional at the contract so an older client still posts, and the citizen form asks for it.
    /// The aggregate keeps the length invariant; this attribute only turns an over-long post into a
    /// 400 before anything is stored or uploaded.
    /// </summary>
    [StringLength(IssueConsts.DescriptionMaxLength)]
    public string? Description { get; set; }

    public List<IRemoteStreamContent> Images { get; set; } = new();
}
