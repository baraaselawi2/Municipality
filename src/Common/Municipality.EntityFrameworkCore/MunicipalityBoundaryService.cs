using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NetTopologySuite.Geometries.Implementation;
using NetTopologySuite.IO;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Municipality.Organizations;

namespace Municipality.EntityFrameworkCore;

/// <summary>
/// WKT parsing, envelope computation, overlap checks and point-in-polygon resolution. Municipalities
/// may touch along their boundary (a shared edge is not an overlap); only interior intersection is
/// refused. Polygons are expected in longitude, latitude order, as WKT specifies.
/// </summary>
public class NtsMunicipalityBoundaryService : IMunicipalityBoundaryService, ITransientDependency
{
    private const string InteriorIntersectsMatrix = "T********";

    /* One services instance for both sides of the parser so every geometry carries SRID 4326. */
    private static readonly NtsGeometryServices Services =
        new(CoordinateArraySequenceFactory.Instance, new PrecisionModel(), 4326);

    private static readonly GeometryFactory GeometryFactory = Services.CreateGeometryFactory(4326);

    private readonly IOrganizationRepository _organizationRepository;

    public NtsMunicipalityBoundaryService(IOrganizationRepository organizationRepository)
    {
        _organizationRepository = organizationRepository;
    }

    public async Task<BoundaryEnvelope> ValidateAsync(
        string wkt,
        Guid? selfOrganizationId,
        CancellationToken cancellationToken = default)
    {
        var geometry = Parse(wkt);

        if (!geometry.IsValid)
        {
            throw new UserFriendlyException(
                "The boundary polygon self-intersects or is otherwise invalid.",
                MunicipalityDomainErrorCodes.BoundaryInvalid);
        }

        var envelope = new BoundaryEnvelope(
            geometry.EnvelopeInternal.MinY,
            geometry.EnvelopeInternal.MaxY,
            geometry.EnvelopeInternal.MinX,
            geometry.EnvelopeInternal.MaxX);

        var others = await _organizationRepository.GetListAsync(
            x => x.Type == OrganizationType.Municipality
                 && x.IsActive
                 && x.BoundaryWkt != null
                 && (selfOrganizationId == null || x.Id != selfOrganizationId),
            includeDetails: false,
            cancellationToken: cancellationToken);

        foreach (var other in others)
        {
            if (!OverlapsEnvelope(envelope, other))
            {
                continue;
            }

            var otherGeometry = Parse(other.BoundaryWkt!);

            if (geometry.Relate(otherGeometry, InteriorIntersectsMatrix))
            {
                throw new UserFriendlyException(
                    $"The boundary overlaps the municipality \"{other.Name}\".",
                    MunicipalityDomainErrorCodes.BoundaryOverlapsMunicipality);
            }
        }

        return envelope;
    }

    public async Task<Guid?> FindMunicipalityIdAtAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        /* The envelope columns narrow the candidates in SQL; the exact test runs in memory on at
         * most the handful of municipalities whose bounding box contains the point. */
        var candidates = await _organizationRepository.GetListAsync(
            x => x.Type == OrganizationType.Municipality
                 && x.IsActive
                 && x.BoundaryWkt != null
                 && x.BoundaryMinLatitude <= latitude
                 && x.BoundaryMaxLatitude >= latitude
                 && x.BoundaryMinLongitude <= longitude
                 && x.BoundaryMaxLongitude >= longitude,
            includeDetails: false,
            cancellationToken: cancellationToken);

        var point = GeometryFactory.CreatePoint(new Coordinate(longitude, latitude));

        foreach (var candidate in candidates)
        {
            var geometry = Parse(candidate.BoundaryWkt!);

            /* Covers, not Contains: a point exactly on a shared border still belongs to the
             * municipality that drew it. */
            if (geometry.Covers(point))
            {
                return candidate.Id;
            }
        }

        return null;
    }

    private static bool OverlapsEnvelope(BoundaryEnvelope envelope, Organization other)
    {
        return other.BoundaryMinLatitude <= envelope.MaxLatitude &&
               other.BoundaryMaxLatitude >= envelope.MinLatitude &&
               other.BoundaryMinLongitude <= envelope.MaxLongitude &&
               other.BoundaryMaxLongitude >= envelope.MinLongitude;
    }

    private static Geometry Parse(string wkt)
    {
        try
        {
            var geometry = new WKTReader(Services).Read(wkt);

            if (geometry is not (Polygon or MultiPolygon))
            {
                throw new UserFriendlyException(
                    "A boundary must be a POLYGON or MULTIPOLYGON in WKT.",
                    MunicipalityDomainErrorCodes.BoundaryInvalid);
            }

            return geometry;
        }
        catch (Exception exception) when (exception is not UserFriendlyException)
        {
            throw new UserFriendlyException(
                $"The boundary could not be parsed: {exception.Message}",
                MunicipalityDomainErrorCodes.BoundaryInvalid);
        }
    }
}
