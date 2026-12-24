using Foundry.Application.Shared;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiRecetteQuery"/> (FR-502), for a person of the company alone
/// (<see cref="IUserAuthorization.RequireInternalUser"/>): the recette address of the API, the owner team the caller
/// manages it for, read from their rights in the catalogue the last pass kept, the team whose address lapsed as it no longer owns the API, and the journal of its decisions, the most recent first. An API not in
/// the catalogue, or private to a team of which the caller is not, answers <see cref="ApiNotInCatalogueException"/>. No other
/// view of the API holds the address: neither those of the partners and of the public, nor the context written for an agent.
/// </summary>
public sealed class ReadApiRecetteUseCase(IKeptCatalogueGateway catalogue, IKeptRecettesGateway journal, IUserAuthorization authorization)
{
    public async Task<ApiRecetteViewModel> HandleAsync(ReadApiRecetteQuery query, CancellationToken cancellationToken)
    {
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization, cancellationToken);
        var entry = kept?.Entries.Named(query.Api) ?? throw new ApiNotInCatalogueException(query.Api);
        var management = OwnerTeamRight.ToManage(query.Api, kept, authorization);
        var decisions = await journal.ReadAsync(query.Api, cancellationToken);
        return new ApiRecetteViewModel(
            decisions.InForce(entry.Import.Owner)?.Value,
            management.Team?.Value,
            decisions.Lapsed(entry.Import.Owner)?.Value,
            [.. decisions.Reverse().Select(RecetteDecisionViewModel.Of)])
        {
            MissingRightIn = management.MissingIn?.Value,
        };
    }
}
