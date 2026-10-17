using Municipality.Localization;
using Volo.Abp.Application.Services;

namespace Municipality.Citizen;

public abstract class MunicipalityCitizenAppService : ApplicationService
{
    protected MunicipalityCitizenAppService()
    {
        LocalizationResource = typeof(MunicipalityResource);
    }
}
