namespace Municipality.Citizen.Permissions;

public static class MunicipalityCitizenPermissions
{
    public const string GroupName = "MunicipalityCitizen";

    public static class Issues
    {
        public const string Default = GroupName + ".Issues";
        public const string Create = Default + ".Create";
        public const string View = Default + ".View";
    }

    public static class Categories
    {
        public const string Default = GroupName + ".Categories";
        public const string View = Default + ".View";
    }

    public static class Notifications
    {
        public const string Default = GroupName + ".Notifications";
        public const string View = Default + ".View";
        public const string MarkAsRead = Default + ".MarkAsRead";
    }
}
