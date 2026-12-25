using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IAssignableApis"/> (A4.1, A4.3): the APIs with a contract of the catalogue the last pass kept, each
/// with its owner of now, and the companies the journal of the openings opens each to. No entry point: Team context's adapter calls it
/// through the interface.
/// </summary>
internal sealed class CatalogueAssignableApis(IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway decisions, IPartnerCompaniesGateway companies) : IAssignableApis
{
    public async Task<AssignableApis> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken) ?? InternalCatalogue.Of([], DateTimeOffset.MinValue);
        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        var hidden = kept.UnassignableBy(teams, privates);
        var opened = await OpeningsAsync(cancellationToken);
        return new AssignableApis(
            [.. kept.Entries.Where(entry => entry.Proposal is null && !hidden.Contains(entry.Api.Identity.Name))
                .Select(entry => new AssignableApi(entry.Api.Identity, entry.Import.Owner, opened(entry.Api.Identity.Name)))],
            hidden, kept.GonePrivate(privates));
    }

    public async Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) => (await OpeningsAsync(cancellationToken))(api);

    /// <summary>The companies the platform knows now that an API is open to, by name.</summary>
    private async Task<Func<ApiName, IReadOnlyList<NamedPartner>>> OpeningsAsync(CancellationToken cancellationToken)
    {
        var decided = await decisions.ReadAsync(cancellationToken);
        var known = await companies.ReadAsync(cancellationToken);
        return api => [.. known.Select(company => company.Declared)
            .Where(company => decided.IsOpen(new PartnerOpening(api, company.Id)))
            .Select(company => new NamedPartner(company.Id, company.Company.Name))];
    }
}
