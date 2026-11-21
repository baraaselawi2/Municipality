using System.IO;
using Microsoft.AspNetCore.Http;
using Volo.Abp.Content;

namespace Municipality.Admin.Controllers;

internal sealed class FormFileRemoteStreamContent : IRemoteStreamContent
{
    private readonly IFormFile _file;
    private Stream? _stream;

    public FormFileRemoteStreamContent(IFormFile file)
    {
        _file = file;
    }

    public string FileName => _file.FileName;

    public string ContentType => _file.ContentType;

    public long? ContentLength => _file.Length;

    public Stream GetStream() => _stream ??= _file.OpenReadStream();

    public void Dispose() => _stream?.Dispose();
}
