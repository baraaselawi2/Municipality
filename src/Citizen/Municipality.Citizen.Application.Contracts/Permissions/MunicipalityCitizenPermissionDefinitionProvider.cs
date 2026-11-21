using Municipality.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Municipality.Citizen.Permissions;

public class MunicipalityCitizenPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(MunicipalityCitizenPermissions.GroupName, L("Permission:MunicipalityCitizen"));

        var issues = group.AddPermission(MunicipalityCitizenPermissions.Issues.Default, L("Permission:Issues"));
        issues.AddChild(MunicipalityCitizenPermissions.Issues.Create, L("Permission:Issues.Create"));
        issues.AddChild(MunicipalityCitizenPermissions.Issues.View, L("Permission:Issues.View"));

        var categories = group.AddPermission(MunicipalityCitizenPermissions.Categories.Default, L("Permission:Categories"));
        categories.AddChild(MunicipalityCitizenPermissions.Categories.View, L("Permission:Categories.View"));

        var notifications = group.AddPermission(MunicipalityCitizenPermissions.Notifications.Default, L("Permission:Notifications"));
        notifications.AddChild(MunicipalityCitizenPermissions.Notifications.View, L("Permission:Notifications.View"));
        notifications.AddChild(MunicipalityCitizenPermissions.Notifications.MarkAsRead, L("Permission:Notifications.MarkAsRead"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<MunicipalityResource>(name);
    }
}
