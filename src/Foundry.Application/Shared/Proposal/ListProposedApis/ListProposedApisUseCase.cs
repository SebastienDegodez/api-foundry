using Foundry.Domain.Proposal;

namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Handles <see cref="ListProposedApisQuery"/> (EP-001-S15, FR-107, NFR-02): the contracts proposed from traffic in every
/// team space that keeps some, team space by team space in the order of <see cref="IProposedContractSpacesGateway"/>, each
/// as <see cref="ProposedApiViewModel"/>, public facts only. Published to the catalogue, which shows the APIs without
/// contract.
/// </summary>
public sealed class ListProposedApisUseCase(IProposedContractSpacesGateway spaces, IProposedContractRepository contracts)
{
    public IReadOnlyList<ProposedApiViewModel> Handle(ListProposedApisQuery query) =>
        [.. spaces.TeamSpaces().SelectMany(contracts.AllIn).Select(ProposedApiReading.Of)];
}
