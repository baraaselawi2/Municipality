namespace Municipality.Issues;

public static class IssueConsts
{
    public const int TrackingNumberMaxLength = 32;
    public const int AddressMaxLength = 512;
    public const int DescriptionMaxLength = 4000;
    public const int RejectionReasonMaxLength = 1000;
    public const int MaxImageCount = 3;
    public const int MaxResolutionAttachmentCount = 5;
    public const long MaxFileBytes = 5 * 1024 * 1024;
    public const string AllowedImageContentTypes = "image/jpeg,image/png,image/webp";
}
