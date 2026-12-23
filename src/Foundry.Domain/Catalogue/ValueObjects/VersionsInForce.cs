using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The versions the passes of the projection saw in force, first-class collection (FR-405): each version once, kept for good,
/// even once Microcks no longer holds its API, so that a pull request that proposes its number again does not make it a
/// version only proposed. A version Microcks holds for the replays of its pull request (FR-302) is the most recent of its API
/// without being in force: it stays set apart (<see cref="OnlyProposed"/>) while it is, until its pull request is merged.
/// </summary>
public sealed class VersionsInForce : IEnumerable<ApiIdentity>
{
    private readonly HashSet<ApiIdentity> versions;
    private readonly HashSet<ApiIdentity> onlyProposed;

    private VersionsInForce(IEnumerable<ApiIdentity> versions, IEnumerable<ApiIdentity> onlyProposed)
    {
        this.versions = [.. versions];
        this.onlyProposed = [.. onlyProposed];
    }

    /// <summary>Before the first pass.</summary>
    public static VersionsInForce None { get; } = new([], []);

    /// <summary>The versions set apart: a pull request proposed them, and none is known to be merged.</summary>
    public IReadOnlyCollection<ApiIdentity> OnlyProposed => onlyProposed;

    /// <summary>These versions seen in force and these set apart, as a pass kept them.</summary>
    public static VersionsInForce Of(IEnumerable<ApiIdentity> versions, IEnumerable<ApiIdentity> onlyProposed) => new(versions, onlyProposed);

    /// <summary>Whether a pass saw this version in force.</summary>
    public bool Hold(ApiIdentity version) => versions.Contains(version);

    /// <summary>
    /// These versions and those a pass with these entries and these comparisons has in force: the version of each entry with a
    /// contract, unless it is set apart. The comparison of a version Microcks holds may be gone, since it then proposes
    /// nothing: a version set apart stays so while it is the version of an entry.
    /// </summary>
    public VersionsInForce SeenIn(CatalogueEntries entries, VersionComparisons comparisons)
    {
        var held = entries.Where(entry => entry.Proposal is null).Select(entry => entry.Api.Identity).ToHashSet();
        var apart = onlyProposed.Where(held.Contains)
            .Concat(comparisons.Select(comparison => comparison.Replayed()).Where(comparisons.OnlyPropose))
            .Where(version => !comparisons.Merge(version))
            .ToHashSet();
        return new(versions.Concat(held.Except(apart)), apart);
    }

    public IEnumerator<ApiIdentity> GetEnumerator() => versions.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
