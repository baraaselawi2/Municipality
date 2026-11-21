using Municipality.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Municipality.Admin.Permissions;

public class MunicipalityAdminPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var group = context.AddGroup(MunicipalityAdminPermissions.GroupName, L("Permission:MunicipalityAdmin"));

        var issues = group.AddPermission(MunicipalityAdminPermissions.Issues.Default, L("Permission:Issues"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.View, L("Permission:Issues.View"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.SetPriority, L("Permission:Issues.SetPriority"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.AssignTeam, L("Permission:Issues.AssignTeam"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.SubmitResolution, L("Permission:Issues.SubmitResolution"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.MarkWorkReady, L("Permission:Issues.MarkWorkReady"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.Verify, L("Permission:Issues.Verify"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.RejectResolution, L("Permission:Issues.RejectResolution"));
        issues.AddChild(MunicipalityAdminPermissions.Issues.RequestSupport, L("Permission:Issues.RequestSupport"));

        var teams = group.AddPermission(MunicipalityAdminPermissions.Teams.Default, L("Permission:Teams"));
        teams.AddChild(MunicipalityAdminPermissions.Teams.View, L("Permission:Teams.View"));
        teams.AddChild(MunicipalityAdminPermissions.Teams.Create, L("Permission:Teams.Create"));
        teams.AddChild(MunicipalityAdminPermissions.Teams.Update, L("Permission:Teams.Update"));
        teams.AddChild(MunicipalityAdminPermissions.Teams.ManageMembers, L("Permission:Teams.ManageMembers"));
        teams.AddChild(MunicipalityAdminPermissions.Teams.AssignSupervisor, L("Permission:Teams.AssignSupervisor"));

        var organizations = group.AddPermission(MunicipalityAdminPermissions.Organizations.Default, L("Permission:Organizations"));
        organizations.AddChild(MunicipalityAdminPermissions.Organizations.View, L("Permission:Organizations.View"));
        organizations.AddChild(MunicipalityAdminPermissions.Organizations.Create, L("Permission:Organizations.Create"));
        organizations.AddChild(MunicipalityAdminPermissions.Organizations.Update, L("Permission:Organizations.Update"));

        var categories = group.AddPermission(MunicipalityAdminPermissions.Categories.Default, L("Permission:Categories"));
        categories.AddChild(MunicipalityAdminPermissions.Categories.View, L("Permission:Categories.View"));
        categories.AddChild(MunicipalityAdminPermissions.Categories.Manage, L("Permission:Categories.Manage"));

        var supportRequests = group.AddPermission(MunicipalityAdminPermissions.SupportRequests.Default, L("Permission:SupportRequests"));
        supportRequests.AddChild(MunicipalityAdminPermissions.SupportRequests.View, L("Permission:SupportRequests.View"));
        supportRequests.AddChild(MunicipalityAdminPermissions.SupportRequests.Create, L("Permission:SupportRequests.Create"));
        supportRequests.AddChild(MunicipalityAdminPermissions.SupportRequests.Accept, L("Permission:SupportRequests.Accept"));
        supportRequests.AddChild(MunicipalityAdminPermissions.SupportRequests.Reject, L("Permission:SupportRequests.Reject"));
        supportRequests.AddChild(MunicipalityAdminPermissions.SupportRequests.Fulfill, L("Permission:SupportRequests.Fulfill"));

        var reports = group.AddPermission(MunicipalityAdminPermissions.Reports.Default, L("Permission:Reports"));
        reports.AddChild(MunicipalityAdminPermissions.Reports.View, L("Permission:Reports.View"));

        var notifications = group.AddPermission(MunicipalityAdminPermissions.Notifications.Default, L("Permission:Notifications"));
        notifications.AddChild(MunicipalityAdminPermissions.Notifications.View, L("Permission:Notifications.View"));
        notifications.AddChild(MunicipalityAdminPermissions.Notifications.Manage, L("Permission:Notifications.Manage"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<MunicipalityResource>(name);
    }
}
