using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Municipality.Organizations;

/// <summary>
/// A node of the Ministry / Governorate / Municipality hierarchy. The spatial boundary of a
/// municipality is a GIS concern and belongs to Phase 7; it is deliberately not modelled here.
/// </summary>
public class Organization : FullAuditedAggregateRoot<Guid>
{
    public string Name { get; private set; }

    public OrganizationType Type { get; private set; }

    public Guid? ParentOrganizationId { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>
    /// The municipality boundary as WKT, plus its axis-aligned envelope. The domain only stores
    /// the text and the box; parsing and point-in-polygon tests are infrastructure concerns.
    /// </summary>
    public string? BoundaryWkt { get; private set; }

    public double? BoundaryMinLatitude { get; private set; }

    public double? BoundaryMaxLatitude { get; private set; }

    public double? BoundaryMinLongitude { get; private set; }

    public double? BoundaryMaxLongitude { get; private set; }

    protected Organization()
    {
        Name = string.Empty;
    }

    public Organization(
        Guid id,
        string name,
        OrganizationType type,
        Organization? parent = null)
        : base(id)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            OrganizationConsts.NameMaxLength);

        Type = type;
        ParentOrganizationId = parent?.Id;
        IsActive = true;

        Validate(Type, parent);
        EnsureParentActive(parent);
    }

    public void ChangeName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            OrganizationConsts.NameMaxLength);
    }

    public void ChangeParent(Organization? parent)
    {
        ChangeTypeAndParent(Type, parent);
    }

    public void ChangeTypeAndParent(OrganizationType type, Organization? parent)
    {
        Validate(type, parent);
        EnsureParentActive(parent);

        Type = type;
        ParentOrganizationId = parent?.Id;

        if (type != OrganizationType.Municipality)
        {
            ClearBoundary();
        }
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void SetBoundary(string wkt, BoundaryEnvelope envelope)
    {
        EnsureCanHoldBoundary();

        BoundaryWkt = Check.NotNullOrWhiteSpace(wkt, nameof(wkt), 1_048_576);
        BoundaryMinLatitude = envelope.MinLatitude;
        BoundaryMaxLatitude = envelope.MaxLatitude;
        BoundaryMinLongitude = envelope.MinLongitude;
        BoundaryMaxLongitude = envelope.MaxLongitude;
    }

    /// <summary>
    /// Checked before any geometry work: an overlap report about a governorate would send the
    /// operator to fix a polygon that was never allowed in the first place.
    /// </summary>
    public void EnsureCanHoldBoundary()
    {
        /* Only a municipality has a geographic responsibility; routing citizens to a governorate
         * polygon would guess which city owns the point. */
        if (Type != OrganizationType.Municipality)
        {
            throw new UserFriendlyException(
                "Only a municipality organization can hold a boundary.",
                MunicipalityDomainErrorCodes.BoundaryNotOnMunicipality);
        }
    }

    public void ClearBoundary()
    {
        BoundaryWkt = null;
        BoundaryMinLatitude = null;
        BoundaryMaxLatitude = null;
        BoundaryMinLongitude = null;
        BoundaryMaxLongitude = null;
    }

    private static void Validate(OrganizationType type, Organization? parent)
    {
        switch (type)
        {
            case OrganizationType.Ministry:
                if (parent != null)
                {
                    throw new UserFriendlyException(
                        "A Ministry must not have a parent organization.",
                        MunicipalityDomainErrorCodes.OrganizationMinistryMustNotHaveParent);
                }

                break;
            case OrganizationType.Governorate:
                RequireParentOfType(parent, OrganizationType.Ministry, type);
                break;
            case OrganizationType.Municipality:
                RequireParentOfType(parent, OrganizationType.Governorate, type);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown organization type.");
        }
    }

    private static void RequireParentOfType(
        Organization? parent,
        OrganizationType expectedParentType,
        OrganizationType type)
    {
        if (parent == null)
        {
            throw new UserFriendlyException(
                $"A {type} requires a parent {expectedParentType} organization.",
                MunicipalityDomainErrorCodes.OrganizationParentRequired);
        }

        if (parent.Type != expectedParentType)
        {
            throw new UserFriendlyException(
                $"A {type} must be a child of a {expectedParentType} organization.",
                MunicipalityDomainErrorCodes.OrganizationParentTypeMismatch);
        }
    }

    private static void EnsureParentActive(Organization? parent)
    {
        if (parent is { IsActive: false })
        {
            throw new UserFriendlyException(
                "The parent organization is deactivated.",
                MunicipalityDomainErrorCodes.OrganizationParentInactive);
        }
    }
}
