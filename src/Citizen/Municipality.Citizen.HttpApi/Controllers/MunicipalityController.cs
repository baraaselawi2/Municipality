using Municipality.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace Municipality.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class MunicipalityController : AbpControllerBase
{
    protected MunicipalityController()
    {
        LocalizationResource = typeof(MunicipalityResource);
    }
}
