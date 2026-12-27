using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="PlanScoringsCommand"/>, at the end of a pass of the catalogue: gives each API the task of its last contract
/// (<see cref="ScoringTask.For"/>), so that a contract imported is scored though nobody opens its page, and a task that was lost is
/// found again. One whose text is not kept yet is left as it is. A grace that is
/// over ends there. Whatever fails for one API, the others are planned.
/// </summary>
public sealed class PlanScoringsUseCase(IScorableContracts contracts, IScoringTaskRepository tasks, IScoreStoreGateway scores, TimeProvider clock)
{
    public async Task HandleAsync(PlanScoringsCommand command, CancellationToken cancellationToken) =>
        await EachApi.DoAsync(
            await contracts.ApisAsync(cancellationToken),
            api => PlanAsync(api, cancellationToken),
            (api, reason) => new ContractNotScoredException(api, reason));

    private async Task PlanAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        if (await contracts.ContractOfAsync(api, cancellationToken) is not { } contract)
        {
            return;
        }

        var known = await tasks.OfAsync(api.Name, cancellationToken);
        var task = ScoringTask.For(contract.Text, known, await KeptAsync(api, cancellationToken), clock.GetUtcNow());
        if (!ReferenceEquals(task, known))
        {
            await tasks.WriteAsync(task, cancellationToken);
        }
    }

    /// <summary>The score kept, as it is at this date: a grace ends whatever becomes of the last contract.</summary>
    private async Task<ScoreHistory?> KeptAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var kept = await scores.OfAsync(api.Name, cancellationToken);
        var now = kept?.At(clock.GetUtcNow());
        if (now is not null && !ReferenceEquals(now, kept))
        {
            await scores.WriteAsync(now, cancellationToken);
        }

        return now;
    }
}
