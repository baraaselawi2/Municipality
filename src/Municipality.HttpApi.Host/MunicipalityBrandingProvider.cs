using Microsoft.Extensions.Localization;
using Municipality.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace Municipality;

[Dependency(ReplaceServices = true)]
public class MunicipalityBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<MunicipalityResource> _localizer;

    public MunicipalityBrandingProvider(IStringLocalizer<MunicipalityResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];

    public override string? LogoUrl => "~/images/logo/leptonxlite/logo-light-thumbnail.png";

    public override string? LogoIconUrl => "~/images/logo/leptonxlite/logo-dark-thumbnail.png";
}
