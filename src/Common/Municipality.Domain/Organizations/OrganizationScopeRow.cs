using System;

namespace Municipality.Organizations;

/// <summary>
/// The two facts scope resolution reads about a node: which node it is, and whether it counts as a
/// municipality. Nothing else in the subtree is consulted, and a scope is a set of ids rather than an
/// ordered list. Loading the aggregate instead meant that every authorized request paid for the
/// boundary text of the caller's whole branch.
/// </summary>
public sealed record OrganizationScopeRow
{
    public Guid Id { get; init; }

    public OrganizationType Type { get; init; }
}
