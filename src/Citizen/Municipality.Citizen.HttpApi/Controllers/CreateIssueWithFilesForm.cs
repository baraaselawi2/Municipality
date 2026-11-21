using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

namespace Municipality.Controllers;

/// <summary>
/// The upload form for a new issue. Conventional controllers bind their input DTO from the request
/// body, and a multipart body is refused with 415 before the action runs, so <c>CreateAsync</c> is
/// opted out of remote service exposure and published here instead. A create without photos is the
/// same form with no file parts.
/// </summary>
public class CreateIssueWithFilesForm
{
    public Guid CategoryId { get; set; }

    public Guid SubCategoryId { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public string? Address { get; set; }

    public string? Description { get; set; }

    public List<IFormFile> Images { get; set; } = new();
}
