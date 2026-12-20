using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiVisibilityQuery"/> (A5.2, principle 7): the visibility in force of the API, internal before
/// any decision, the owner team of the caller read from their rights in the catalogue the last pass kept, and the journal of
/// its decisions, the most recent first. An API not in the catalogue, or private to a team of which the caller is not, answers <see cref="ApiNotInCatalogueException"/>.
/// </summary>
public sealed class ReadApiVisibilityUseCase(IKeptCatalogueGateway catalogue, IKeptVisibilitiesGateway journal, IUserAuthorization authorization)
{
    public async Task<ApiVisibilityViewModel> HandleAsync(ReadApiVisibilityQuery query, CancellationToken cancellationToken)
    {
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        if (kept?.Entries.Named(query.Api) is null)
        {
            throw new ApiNotInCatalogueException(query.Api);
        }

        var decisions = await journal.ReadAsync(query.Api, cancellationToken);
        return new ApiVisibilityViewModel(
            decisions.Current,
            kept.OwnerTeamOf(query.Api, authorization.TeamSpaces())?.Value,
            [.. decisions.Reverse().Select(VisibilityDecisionViewModel.Of)]);
    }
}
