namespace Municipality.Identity;

/// <summary>
/// The seven application roles. Scope (which organization's data a user may act on)
/// is enforced in the Application layer on top of these roles.
/// </summary>
public static class MunicipalityRoleNames
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Ministry = "Ministry";
    public const string Governorate = "Governorate";
    public const string Municipality = "Municipality";
    public const string Supervisor = "Supervisor";
    public const string Employee = "Employee";
    public const string Citizen = "Citizen";
}
