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

    public List<IRemoteStreamContent> Images { get; set; } = new();
}
