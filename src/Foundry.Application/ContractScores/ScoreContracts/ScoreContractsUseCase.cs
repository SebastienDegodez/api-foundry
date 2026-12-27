using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="ScoreContractsCommand"/>, at the end of a pass of the catalogue: scores the contract the catalogue keeps of
/// each API (<see cref="ScoreHistory.After"/>). One whose text is not kept yet leaves the last score and its date as they are. Whatever fails for one API, the others are scored, and the failures are thrown together at the end. The score is apart from the audit: it reads no rule of a team.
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
                failures.Add(new ContractNotScoredException(api.Name, unscored));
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
        var next = ScoreHistory.After(kept, contract.Text, () => readings.Read(contract.Content, cancellationToken), clock.GetUtcNow());
        if (next is not null && !ReferenceEquals(next, kept))
        {
            // The score of an API is its one write: it takes the stop token, refuses a stop of the host before it writes, and the next pass scores the others.
            await scores.WriteAsync(next, cancellationToken);
        }
    }
}
