using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Who reads what the team of an API wrote beside its contract, its guides and the card of its agent: whoever sees it in the catalogue, once a team owns it. Takes its ports as arguments.</summary>
internal static class TeamWordsReaders
{
    /// <summary>The owner of the API this person sees; refused as an unknown API, or as one no team owns.</summary>
    internal static async Task<ApiOwner> OwnerForAsync(IKeptCatalogueGateway catalogue, IUserAuthorization person, ApiName api, CancellationToken cancellationToken) =>
        (await SeenForAsync(catalogue, person, api, cancellationToken)).Owner;

    /// <summary>That owner, with the catalogue this person sees; refused as <see cref="OwnerForAsync"/>.</summary>
    internal static async Task<(InternalCatalogue Seen, ApiOwner Owner)> SeenForAsync(
        IKeptCatalogueGateway catalogue, IUserAuthorization person, ApiName api, CancellationToken cancellationToken)
    {
        var seen = await SeenCatalogue.ReadAsync(catalogue, person, cancellationToken);
        var entry = seen?.Entries.Named(api) ?? throw new ApiNotInCatalogueException(api);
        seen.RequireOwned(api);
        return (seen, entry.Import.Owner);
    }
}
