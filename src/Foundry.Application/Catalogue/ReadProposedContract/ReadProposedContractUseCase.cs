using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadProposedContractQuery"/> (EP-001-S15, FR-107): the proposed contract of an API without contract
/// as the last pass kept it, its shape only (NFR-02); empty for a name the catalogue does not hold without contract, before
/// the first pass included. Never reads a team space nor Microcks.
/// </summary>
public sealed class ReadProposedContractUseCase(IKeptCatalogueGateway store, IUserAuthorization authorization)
{
    private static readonly ProposedApiContractViewModel None = new(null, null, null, []);

    public async Task<ProposedApiContractViewModel> HandleAsync(ReadProposedContractQuery query, CancellationToken cancellationToken)
    {
        var entry = (await SeenCatalogue.ReadAsync(store, authorization.TeamSpaces(), cancellationToken))?.Entries.Named(query.Api);
        return entry?.Proposal is { } proposal
            ? new(entry.Api.Identity, entry.Import.Owner, CatalogueProposalViewModel.Of(proposal), [.. proposal.Shape.Select(Operation)])
            : None;
    }

    private static ProposedApiOperationViewModel Operation(ShapeOperation operation) =>
        new(operation.Route.Method, operation.Route.Path, [.. operation.Fields.Select(field =>
            new ProposedApiFieldViewModel(field.Spot.Place, field.Spot.Path, field.Kind.Required, [.. field.Kind.Types]))]);
}
