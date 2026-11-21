using System;
using System.Collections.Generic;
using Volo.Abp.Domain.Values;

namespace Municipality.Issues;

/// <summary>
/// Where the citizen reported the problem. The municipality is resolved from this point by
/// infrastructure; the domain only stores the validated coordinate and optional address.
/// </summary>
public class Location : ValueObject
{
    public double Latitude { get; }

    public double Longitude { get; }

    public string? Address { get; }

    public Location(double latitude, double longitude, string? address = null)
    {
        if (latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(
                nameof(latitude),
                "Latitude must be between -90 and 90.");
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(
                nameof(longitude),
                "Longitude must be between -180 and 180.");
        }

        Latitude = latitude;
        Longitude = longitude;

        var trimmed = address?.Trim();
        Address = string.IsNullOrEmpty(trimmed) ? null : trimmed;

        if (Address != null && Address.Length > IssueConsts.AddressMaxLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(address),
                $"The address exceeds {IssueConsts.AddressMaxLength} characters.");
        }
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Latitude;
        yield return Longitude;
        yield return Address ?? string.Empty;
    }
}
