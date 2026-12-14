namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the contracts proposed from traffic, in every team space, with public facts only (<see cref="ProposedApiRecord"/>,
/// never the reason of a decision nor who decided). The pass of the catalogue lists through it the APIs without contract
/// (EP-001-S15, FR-107); an adapter of Infrastructure translates the published query of Proposal and decision.
/// </summary>
public interface IProposedApisGateway
{
    IReadOnlyList<ProposedApiRecord> Proposed();

    /// <summary>The async twin of <see cref="Proposed"/>.</summary>
    ValueTask<IReadOnlyList<ProposedApiRecord>> ProposedAsync(CancellationToken cancellationToken);
}
