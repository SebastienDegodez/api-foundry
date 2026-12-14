using Foundry.Application.Proposal.Published;
using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The implementation of <see cref="IProposedApis"/> (EP-001-S15, FR-107, NFR-02): the contracts proposed from traffic in every
/// team space that keeps some, team space by team space in the order of <see cref="IProposedContractSpacesGateway"/>, each as
/// <see cref="ProposedApi"/>, public facts only. Public, not a use case: it has no entry point, and the downstream
/// adapters of the catalogue call it through the interface.
/// </summary>
public sealed class ProposedApiList(IProposedContractSpacesGateway spaces, IProposedContractRepository contracts) : IProposedApis
{
    public async ValueTask<IReadOnlyList<ProposedApi>> ProposedAsync(CancellationToken cancellationToken)
    {
        var proposed = new List<ProposedApi>();
        foreach (var teamSpace in await spaces.TeamSpacesAsync(cancellationToken))
        {
            proposed.AddRange((await contracts.AllInAsync(teamSpace, cancellationToken)).Select(ProposedApiReading.Of));
        }

        return proposed;
    }
}
