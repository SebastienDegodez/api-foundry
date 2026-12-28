using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.Contract;
using Foundry.Domain.ContractScores;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// Adapter of <see cref="IScorableContracts"/>: the contracts the catalogue publishes (<see cref="IKeptContracts"/>), each named by the print of its text,
/// beside the state of the card of the agent that serves the API (<see cref="IAgentCardStates"/>).
/// </summary>
internal sealed class CatalogueScorableContracts(IKeptContracts contracts, IAgentCardStates cards) : IScorableContracts
{
    public Task<IReadOnlyList<ApiIdentity>> ApisAsync(CancellationToken cancellationToken) => contracts.ApisAsync(cancellationToken);

    public async Task<ScorableContract?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await contracts.ContractOfAsync(api, cancellationToken) is { } text ? new(new ScoredText(api, new ScoredFiles(ContractPrint.Of(text).Digest, await CardOfAsync(api, cancellationToken))), text) : null;

    private async Task<AgentCardStanding> CardOfAsync(ApiIdentity api, CancellationToken cancellationToken) => await cards.OfAsync(api.Name, cancellationToken) switch
    {
        AgentCardState.Published => AgentCardStanding.Valid,
        AgentCardState.ToCorrect => AgentCardStanding.Invalid,
        _ => AgentCardStanding.None,
    };
}
