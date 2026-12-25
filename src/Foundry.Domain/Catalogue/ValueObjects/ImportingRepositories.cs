using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The repositories the Microcks importers of an API read, bound to a team or not, and those they lost their link to: what tells its
/// owner again once an administrator attaches or detaches one (API ownership rule, A2.8), without waiting for the next pass.
/// </summary>
public sealed record ImportingRepositories(ValueList<RepositoryName> Read, ValueList<RepositoryName> Unlinked)
{
    /// <summary>Every repository named.</summary>
    public IEnumerable<RepositoryName> All => Read.Union(Unlinked);

    /// <summary>The owner of the API, these repositories owned so.</summary>
    internal ApiOwner OwnedBy(Func<RepositoryName, ApiOwner> ownerOf) => ApiOwner.OfImporter(TeamsOf(Read, ownerOf), TeamsOf(Unlinked, ownerOf));

    /// <summary>The first repository read that a team owns, these repositories owned so; none when no team owns one.</summary>
    internal RepositoryName? BoundBy(Func<RepositoryName, ApiOwner> ownerOf) => Read.FirstOrDefault(repository => ownerOf(repository).Teams.Count > 0);

    private static List<TeamSpaceId> TeamsOf(IEnumerable<RepositoryName> repositories, Func<RepositoryName, ApiOwner> ownerOf) =>
        [.. repositories.SelectMany(repository => ownerOf(repository).Teams).Distinct()];
}
