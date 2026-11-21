using System;
using Municipality.Issues;

namespace Municipality.Admin.Issues;

/// <summary>
/// A file fetched from storage. ABP's own result types are not in the referenced packages; this is
/// the same shape, and the conventional controller serves it as JSON (base64).
/// </summary>
public class FileContentDto
{
    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public byte[] Content { get; set; } = Array.Empty<byte>();
}
