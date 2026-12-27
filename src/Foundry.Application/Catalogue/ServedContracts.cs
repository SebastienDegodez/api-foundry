using Foundry.Application.Catalogue.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The implementation of <see cref="IServedContracts"/>: the version a pass of the catalogue would keep of an API, by the same
/// rule (<see cref="CatalogueEntries.MostRecentOf"/>), and its text, read in Microcks as the pass reads them. No entry point.
/// </summary>
public sealed class ServedContracts(IServedApiOwnerships ownership, IApiContractTextsGateway contracts) : IServedContracts
{
    public async Task<ServedContract?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        try
        {
            var versions = (await ownership.ServedAsync(cancellationToken)).Where(served => served.Api.Name == api);
            var shown = CatalogueEntries.MostRecentOf(versions.Select(served => new CatalogueEntry(new ServedApi(served.Api, served.Protocol), new ApiImport(served.Owner, served.Origin())))).Named(api);
            return shown is not null && await TextOfAsync(shown.Api, cancellationToken) is { } text
                ? new ServedContract(shown.Api.Identity, text, [.. shown.Import.Owner.Teams])
                : null;
        }
        catch (Exception unanswered) when (unanswered is CatalogueMicrocksUnavailableException or CatalogueContractUnavailableException)
        {
            return null;
        }
    }

    /// <summary>The text of the contract of this API, by its sort; none for an API whose contract Foundry does not score.</summary>
    private async Task<string?> TextOfAsync(ServedApi api, CancellationToken cancellationToken) =>
        api.HasOpenApiContract() ? (await contracts.TextOfAsync(api.Identity, cancellationToken))?.Content
        : api.ServesEvents() ? (await contracts.EventOperationsAsync(api.Identity, cancellationToken))?.Text
        : null;
}
