namespace Municipality.Admin.Permissions;

public static class MunicipalityAdminPermissions
{
    public const string GroupName = "MunicipalityAdmin";

    public static class Issues
    {
        public const string Default = GroupName + ".Issues";
        public const string View = Default + ".View";
        public const string SetPriority = Default + ".SetPriority";
        public const string AssignTeam = Default + ".AssignTeam";
        public const string SubmitResolution = Default + ".SubmitResolution";
        public const string MarkWorkReady = Default + ".MarkWorkReady";
        public const string Verify = Default + ".Verify";
        public const string RejectResolution = Default + ".RejectResolution";
        public const string RequestSupport = Default + ".RequestSupport";
    }

    public static class Teams
    {
        public const string Default = GroupName + ".Teams";
        public const string View = Default + ".View";
        public const string Create = Default + ".Create";
        public const string Update = Default + ".Update";
        public const string ManageMembers = Default + ".ManageMembers";
        public const string AssignSupervisor = Default + ".AssignSupervisor";
    }

    public static class Organizations
    {
        public const string Default = GroupName + ".Organizations";
        public const string View = Default + ".View";
        public const string Create = Default + ".Create";
        public const string Update = Default + ".Update";
    }

    public static class Categories
    {
        public const string Default = GroupName + ".Categories";
        public const string View = Default + ".View";
        public const string Manage = Default + ".Manage";
    }

    public static class SupportRequests
    {
        public const string Default = GroupName + ".SupportRequests";
        public const string View = Default + ".View";
        public const string Create = Default + ".Create";
        public const string Accept = Default + ".Accept";
        public const string Reject = Default + ".Reject";
        public const string Fulfill = Default + ".Fulfill";
    }

    public static class Reports
    {
        public const string Default = GroupName + ".Reports";
        public const string View = Default + ".View";
    }

    public static class Notifications
    {
        public const string Default = GroupName + ".Notifications";
        public const string View = Default + ".View";
        public const string Manage = Default + ".Manage";
    }
}
