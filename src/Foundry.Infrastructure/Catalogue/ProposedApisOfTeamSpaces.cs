using Foundry.Application.Catalogue;
using Foundry.Application.Proposal.Published;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The contracts proposed from traffic in every team space, as the pass of the catalogue reads them (EP-001-S15): the
/// published query of Proposal and decision, <see cref="IProposedApis"/>.
/// </summary>
public sealed class ProposedApisOfTeamSpaces(IProposedApis proposed) : IProposedApisGateway
{
    public IReadOnlyList<ProposedApiViewModel> Proposed() => proposed.Proposed();
}
