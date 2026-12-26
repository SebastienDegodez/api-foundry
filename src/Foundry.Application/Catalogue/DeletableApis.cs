using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The catalogue, the APIs deleted from it included, those private to their team (A5.2), and the companies an API of some name is open to
/// (A2.9).
/// </summary>
public sealed record DeletableApis(InternalCatalogue Catalogue, PrivateApis Privates, Func<ApiName, IReadOnlyList<NamedPartner>> Opened)
{
    /// <summary>
    /// The names an administrator of these teams must not be told of: the private APIs of the teams they are not in, but one that no team
    /// owns, which nobody else could delete, and those the catalogue holds no more, whose team it cannot tell.
    /// </summary>
    internal IReadOnlySet<ApiName> HiddenFrom(IReadOnlyCollection<TeamSpaceId> teams) =>
        Catalogue.UnassignableBy(teams, Privates).Union(Catalogue.GonePrivate(Privates)).ToHashSet();

    /// <summary>The API of this name, whose contract Microcks holds; none otherwise: what is deduced from the traffic is rejected with its proposed contract.</summary>
    internal CatalogueEntry? WithContract(ApiName api) => Catalogue.Entries.Named(api) is { Proposal: null } entry ? entry : null;

    /// <summary>The companies that read this API as long as it is not deleted.</summary>
    internal IReadOnlyList<NamedPartner> ReadersOf(ApiName api) => Catalogue.ShowsOutside(api, Privates) ? Opened(api) : [];
}
