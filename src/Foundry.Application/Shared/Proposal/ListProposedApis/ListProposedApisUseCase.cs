#pragma warning disable CS9113, CA1822 // DISTILL skeleton: DELIVER reads the team spaces and their proposed contracts.
using Foundry.Domain.Proposal;

namespace Foundry.Application.Shared.Proposal;

/// <summary>
/// Handles <see cref="ListProposedApisQuery"/> (EP-001-S15, FR-107, NFR-02): the contracts proposed from traffic in every
/// team space that keeps some, each as <see cref="ProposedApiViewModel"/>, public facts only. Published to the catalogue,
/// which shows the APIs without contract.
/// </summary>
public sealed class ListProposedApisUseCase(IProposedContractSpacesGateway spaces, IProposedContractRepository contracts)
{
    public IReadOnlyList<ProposedApiViewModel> Handle(ListProposedApisQuery query) => [];
}
