using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IDiscoverableApisGateway"/> (FR-501): asks the Foundry instance, with the person's identity, for the
/// internal view of the catalogue in the scope chosen (<c>GET /api/portal/catalogue</c>), as the portal shows it: an API
/// hidden from the person is not in it. A refusal of the instance passes as it is (<see cref="FoundryRefusedException"/>);
/// an answer without a list is no catalogue (<see cref="CatalogueAnswerUnreadableException"/>), never an empty one.
/// </summary>
internal sealed class PortalDiscoverableApis(FoundryInstance foundry) : IDiscoverableApisGateway
{
    public async Task<DiscoveredApisViewModel> ServedAsync(CatalogueScopeChoice scope, CancellationToken cancellationToken)
    {
        var catalogue = await foundry.CatalogueAsync(NameOf(scope), cancellationToken);
        if (catalogue.Path("apis") is not { IsArray: true } apis)
        {
            throw new CatalogueAnswerUnreadableException();
        }

        return new DiscoveredApisViewModel(DateOf(catalogue.Path("verifiedAt")), [.. apis.Elements().Select(Api)]);
    }

    private static string NameOf(CatalogueScopeChoice scope) => scope switch
    {
        CatalogueScopeChoice.Mine => "mine",
        CatalogueScopeChoice.Common => "common",
        _ => "all",
    };

    private static DiscoveredApiViewModel Api(JsonTree api) => new(
        ApiIdentity.Of(api.Path("name").AsText(), api.Path("version").AsText()),
        new CataloguedApi(PortalPages.OwnerOf(api), new ApiProtocol(api.Path("protocol").AsText())),
        DateOf(api.Path("importedAt")),
        DivergencesOf(api.Path("divergences")));

    /// <summary>The divergences and the date of their check; none while no traffic of the API was observed.</summary>
    private static DiscoveredDivergencesViewModel? DivergencesOf(JsonTree divergences) =>
        DateOf(divergences.Path("checkedAt")) is { } checkedAt
            ? new DiscoveredDivergencesViewModel(CountOf(divergences.Path("breaking")), CountOf(divergences.Path("nonBreaking")), CountOf(divergences.Path("accepted")), checkedAt)
            : null;

    private static int CountOf(JsonTree count) => count.AsInt(0);

    private static DateTimeOffset? DateOf(JsonTree date) =>
        DateTimeOffset.TryParse(date.AsText(string.Empty), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var read) ? read : null;
}
