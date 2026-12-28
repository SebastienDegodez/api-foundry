using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Who reads the guides of an API: whoever sees it in the catalogue, and every API that shares its folder, once a team owns it. Takes its ports as arguments.</summary>
internal static class GuideReaders
{
    /// <summary>
    /// The guides this person reads of the API; refused as an unknown API, or as one no team owns. Guides kept from the person are answered as none,
    /// so that nothing tells of a private API.
    /// </summary>
    internal static async Task<GuidesOfOwner> GuidesForAsync(
        IKeptCatalogueGateway catalogue, IKeptApiGuidesGateway guides, IUserAuthorization person, ApiName api, CancellationToken cancellationToken)
    {
        var seen = await SeenCatalogue.ReadAsync(catalogue, person, cancellationToken);
        var entry = seen?.Entries.Named(api) ?? throw new ApiNotInCatalogueException(api);
        seen.RequireOwned(api);
        var kept = await guides.OfAsync(api, cancellationToken);
        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        return new GuidesOfOwner(entry.Import.Owner, kept.ReadIn(seen, privates), kept.AreSharedWithAny(privates));
    }
}

/// <summary>The guides a person reads of an API: its owner, the guides, and whether a private API keeps them from other teams.</summary>
internal sealed record GuidesOfOwner(ApiOwner Owner, ApiGuides Guides, bool SharedWithPrivate);
