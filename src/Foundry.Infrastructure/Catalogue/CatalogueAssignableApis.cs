using Foundry.Application.Catalogue;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The implementation of <see cref="IAssignableApis"/> (A4.1, A4.3): the APIs with a contract of the catalogue the last pass kept, each
/// with its owner of now, and the companies the journal of the openings opens each to. No entry point: Team context's adapter calls it
/// through the interface.
/// </summary>
internal sealed class CatalogueAssignableApis(
    IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway decisions, IPartnerCompaniesGateway companies, ITeamSpaceRepositoryOwners owners) : IAssignableApis
{
    public async Task<AssignableApis> ReadAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken)
    {
        var kept = await catalogue.ReadAsync(cancellationToken) ?? InternalCatalogue.Of([], DateTimeOffset.MinValue);
        var privates = await catalogue.PrivateApisAsync(cancellationToken);
        var hidden = kept.UnassignableBy(teams, privates);
        var held = await HeldByTheirAssignmentAloneAsync(kept, cancellationToken);
        var opened = await PartnerOpeningsNow.ReadAsync(decisions, companies, cancellationToken);
        return new AssignableApis(
            [.. kept.Entries.Where(entry => entry.Proposal is null && !hidden.Contains(entry.Api.Identity.Name))
                .Select(entry => new AssignableApi(entry.Api.Identity, entry.Import.Owner, opened(entry.Api.Identity.Name))
                {
                    OwnerlessOnceWithdrawn = held.Contains(entry.Api.Identity.Name),
                })],
            hidden, kept.GonePrivate(privates));
    }

    public async Task<IReadOnlyList<NamedPartner>> PartnersOfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await PartnerOpeningsNow.ReadAsync(decisions, companies, cancellationToken))(api);

    /// <summary>The APIs that would have no owner without their assignment (A4.2); none told while the repositories of the teams cannot be read, since they tell the owner.</summary>
    private async Task<IReadOnlyList<ApiName>> HeldByTheirAssignmentAloneAsync(InternalCatalogue kept, CancellationToken cancellationToken)
    {
        try
        {
            var known = await owners.OwnersOfAsync([.. kept.ImportingRepositories()], cancellationToken);
            return kept.LeftUnownedUnder(repository => known[repository], AssignedApis.None);
        }
        catch (TeamRepositoriesUnreadableException)
        {
            return [];
        }
    }
}
