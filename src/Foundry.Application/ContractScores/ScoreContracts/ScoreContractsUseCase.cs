using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ScoreContractsCommand"/>, at the end of a pass of the catalogue: scores by the grid of the instance
/// (<see cref="ScoringGrid"/>) the contract of each API whose text, or whose grid, is not the one of its last score, and keeps
/// it dated by the clock of the pass, with what moved since the score before it and why. A contract that cannot be read, or whose text is not kept yet, leaves the last score
/// and its date as they are. Whatever fails for one API, the others are scored, and the failures are thrown together at the end. The score is apart from the audit: it reads no rule of a team.
/// </summary>
public sealed class ScoreContractsUseCase(IScorableContracts contracts, IContractReadingsGateway readings, IScoreStoreGateway scores, TimeProvider clock)
{
    public async Task HandleAsync(ScoreContractsCommand command, CancellationToken cancellationToken)
    {
        var failures = new List<Exception>();
        foreach (var api in await contracts.ApisAsync(cancellationToken))
        {
            try
            {
                await ScoreAsync(api, cancellationToken);
            }
            catch (Exception unscored) when (unscored is not (OperationCanceledException or OutOfMemoryException))
            {
                failures.Add(new ContractNotScoredException(api, unscored));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    private async Task ScoreAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (await contracts.ContractOfAsync(api, cancellationToken) is not { } contract)
        {
            return;
        }

        var kept = await scores.OfAsync(api.Name, cancellationToken);
        if (kept?.Last.Holds(contract.Text) is not true && readings.Read(contract.Content, cancellationToken) is { } read)
        {
            var next = KeptScore.Of(contract.Text, read, clock.GetUtcNow());
            // The score of an API is its one write: it takes the stop token, refuses a stop of the host before it writes, and the next pass scores the others.
            await scores.WriteAsync(kept?.Then(next) ?? ScoreHistory.StartedBy(next), cancellationToken);
        }
    }
}
