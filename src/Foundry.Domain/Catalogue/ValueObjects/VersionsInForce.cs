using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The versions the passes of the projection saw in force, first-class collection (FR-405): each version once, kept for good,
/// even once Microcks no longer holds its API, so that a pull request that proposes its number again does not make it a
/// version only proposed.
/// </summary>
public sealed class VersionsInForce : IEnumerable<ApiIdentity>
{
    private readonly HashSet<ApiIdentity> versions;

    private VersionsInForce(IEnumerable<ApiIdentity> versions)
    {
        this.versions = [.. versions];
    }

    /// <summary>Before the first pass.</summary>
    public static VersionsInForce None { get; } = new([]);

    /// <summary>These versions, as a pass kept them.</summary>
    public static VersionsInForce Of(IEnumerable<ApiIdentity> versions) => new(versions);

    /// <summary>Whether a pass saw this version in force.</summary>
    public bool Hold(ApiIdentity version) => versions.Contains(version);

    /// <summary>These versions and those these entries have in force; an API without contract has none.</summary>
    public VersionsInForce With(CatalogueEntries entries) =>
        new(versions.Concat(entries.Where(entry => entry.Proposal is null).Select(entry => entry.Api.Identity)));

    public IEnumerator<ApiIdentity> GetEnumerator() => versions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
