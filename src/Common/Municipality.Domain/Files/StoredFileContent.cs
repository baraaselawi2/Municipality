using System.IO;
using Volo.Abp.BlobStoring;

namespace Municipality.Files;

public record StoredFileContent(Stream Content, string ContentType);
