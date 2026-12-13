using Foundry.Application.Proposal.Published;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Port: the contracts Proposal and decision proposed from traffic, in every team space, as its published language gives
/// them (<see cref="ProposedApiViewModel"/>: public facts only, never the reason of a decision nor who decided). The pass
/// of the catalogue lists through it the APIs without contract (EP-001-S15, FR-107); an adapter of Infrastructure asks the
/// published query.
/// </summary>
public interface IProposedApisGateway
{
    IReadOnlyList<ProposedApiViewModel> Proposed();
}
