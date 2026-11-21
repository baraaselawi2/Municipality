using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

namespace Municipality.Admin.Controllers;

/// <summary>
/// A resolution carries photo proof — the accepted types are the ones <c>ImageInspector</c> checks
/// the bytes against — and a conventional controller refuses a multipart body with 415, so
/// <c>SubmitResolutionAsync</c> is opted out of remote service exposure and published here. The
/// form's field names match the DTO the application service validates.
/// </summary>
public class SubmitResolutionWithFilesForm
{
    public Guid IssueId { get; set; }

    public string Description { get; set; } = string.Empty;

    public List<IFormFile> Files { get; set; } = new();
}
