using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Proposal;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The contracts proposed from traffic in every team space, as the pass of the catalogue reads them (EP-001-S15): the
/// published query of Proposal and decision, <see cref="ListProposedApisUseCase"/>.
/// </summary>
public sealed class ProposedApisOfTeamSpaces(ListProposedApisUseCase proposed) : IProposedApisGateway
{
    public IReadOnlyList<ProposedApiViewModel> Proposed() => proposed.Handle(new ListProposedApisQuery());
}
