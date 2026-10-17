using Volo.Abp.Settings;

namespace Municipality.Settings;

public class MunicipalitySettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(MunicipalitySettings.MySetting1));
    }
}
