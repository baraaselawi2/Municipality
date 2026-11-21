using System;
using Municipality.Issues;

namespace Municipality.Citizen.Issues;

/// <summary>
/// A file fetched from storage, served as JSON by the conventional controller.
/// </summary>
public class FileContentDto
{
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public byte[] Content { get; set; } = Array.Empty<byte>();
}
