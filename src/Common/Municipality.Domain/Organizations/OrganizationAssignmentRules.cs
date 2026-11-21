using System;
using System.Collections.Generic;
using Municipality.Identity;

namespace Municipality.Organizations;

public static class OrganizationAssignmentRules
{
    private static readonly Dictionary<string, OrganizationType> AssignedOrganizationTypeByRoleName = new()
    {
        [MunicipalityRoleNames.Ministry] = OrganizationType.Ministry,
        [MunicipalityRoleNames.Governorate] = OrganizationType.Governorate,
        [MunicipalityRoleNames.Municipality] = OrganizationType.Municipality,
        [MunicipalityRoleNames.Supervisor] = OrganizationType.Municipality,
        [MunicipalityRoleNames.Employee] = OrganizationType.Municipality
    };

    public static bool AllowsAssignment(
        IEnumerable<string> roleNames,
        OrganizationType organizationType,
        string? requiredRoleName = null)
    {
        foreach (var roleName in roleNames)
        {
            if (requiredRoleName != null && roleName != requiredRoleName)
            {
                continue;
            }

            if (AssignedOrganizationTypeByRoleName.TryGetValue(roleName, out var allowedType) &&
                allowedType == organizationType)
            {
                return true;
            }
        }

        return false;
    }
}
