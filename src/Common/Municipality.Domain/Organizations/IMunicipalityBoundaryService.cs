using System;
using System.Threading;
using System.Threading.Tasks;

namespace Municipality.Organizations;

/// <summary>
/// Resolves a reported point to the municipality responsible for it and validates WKT boundaries.
/// The implementation lives with the spatial library; the domain only exchanges strings,
/// envelopes and ids.
/// </summary>
public interface IMunicipalityBoundaryService
{
    /// <summary>
    /// Parses the WKT, returns its envelope, and refuses polygons that overlap another active
    /// municipality. Throws a UserFriendlyException (BoundaryInvalid / BoundaryOverlapsMunicipality).
    /// </summary>
    Task<BoundaryEnvelope> ValidateAsync(
        string wkt,
        Guid? selfOrganizationId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The active municipality whose polygon contains the point, or null when no boundary does.
    /// </summary>
    Task<Guid?> FindMunicipalityIdAtAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}
