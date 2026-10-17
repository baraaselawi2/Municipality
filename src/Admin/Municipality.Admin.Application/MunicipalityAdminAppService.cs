using Municipality.Localization;
using Volo.Abp.Application.Services;

namespace Municipality.Admin;

public abstract class MunicipalityAdminAppService : ApplicationService
{
    protected MunicipalityAdminAppService()
    {
        LocalizationResource = typeof(MunicipalityResource);
    }
}
