using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp;
using Municipality.Issues;

namespace Municipality.Files;

/// <summary>
/// Server-side acceptance of an uploaded file. The declared content type is never trusted: the
/// first bytes decide, and only jpeg, png and webp pass.
/// </summary>
public static class ImageInspector
{
    public static async Task<string> EnsureAcceptedImageAsync(
        Stream content,
        long declaredLength,
        CancellationToken cancellationToken = default)
    {
        if (declaredLength <= 0 || declaredLength > IssueConsts.MaxFileBytes)
        {
            throw new UserFriendlyException(
                $"Files must be between 1 byte and {IssueConsts.MaxFileBytes / (1024 * 1024)} MB.",
                MunicipalityDomainErrorCodes.IssueFileNotAccepted);
        }

        var header = new byte[12];
        var read = 0;

        while (read < header.Length)
        {
            var n = await content.ReadAsync(header.AsMemory(read, header.Length - read), cancellationToken);

            if (n == 0)
            {
                break;
            }

            read += n;
        }

        var detected = Detect(header, read);

        if (content.CanSeek)
        {
            content.Position = 0;
        }

        if (detected == null)
        {
            throw new UserFriendlyException(
                "Only JPEG, PNG and WebP images are accepted.",
                MunicipalityDomainErrorCodes.IssueFileNotAccepted);
        }

        return detected;
    }

    private static string? Detect(byte[] header, int read)
    {
        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (read >= 8 &&
            header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            return "image/png";
        }

        if (read >= 12 &&
            header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
            header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P')
        {
            return "image/webp";
        }

        return null;
    }
}
