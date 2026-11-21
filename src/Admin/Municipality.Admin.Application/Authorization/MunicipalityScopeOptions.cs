using System.Collections.Generic;
using Municipality.Identity;

namespace Municipality.Admin.Authorization;

public class MunicipalityScopeOptions
{
    /// <summary>
    /// A user carrying one of these roles is unscoped and may act on any organization or team.
    /// Every other user is bounded by their own assignments, and a user without any assignment
    /// resolves to an empty scope rather than an unscoped one.
    /// </summary>
    public List<string> GlobalScopeRoleNames { get; set; } = new() { MunicipalityRoleNames.SuperAdmin };
}
