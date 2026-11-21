using Municipality.Organizations;

namespace Municipality.Admin.Organizations;

public class SetOrganizationBoundaryDto
{
    /// <summary>
    /// WKT POLYGON or MULTIPOLYGON in longitude, latitude order. Null clears the boundary.
    /// </summary>
    public string? Wkt { get; set; }
}
