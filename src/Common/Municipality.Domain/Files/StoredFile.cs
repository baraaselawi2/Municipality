using System;

namespace Municipality.Files;

/// <summary>
/// Metadata for a file that the application layer has already validated and uploaded; the domain
/// stores only the descriptor, never the bytes.
/// </summary>
public record StoredFile(Guid Id, string FileName, string ContentType, long FileSize, string StorageKey);
