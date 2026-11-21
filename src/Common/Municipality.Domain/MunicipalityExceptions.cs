using Volo.Abp;

namespace Municipality;

public static class MunicipalityExceptions
{
    /// <summary>
    /// The single answer used for "this record is not available to you", whether it is missing or
    /// outside the caller's scope. The HTTP host maps this code to 404, because the default
    /// UserFriendlyException status would be 403 and would confirm that the hidden record exists.
    /// </summary>
    public static UserFriendlyException NotFound()
    {
        return new UserFriendlyException(
            "The requested record was not found.",
            MunicipalityDomainErrorCodes.RecordNotFound);
    }
}
