using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="PlanScoringsCommand"/>, at the end of a pass of the catalogue: gives each API the task of its last contract
/// (<see cref="ScoringTask.For"/>), so that a contract imported is scored though nobody opens its page, and a task that was lost is
/// found again. One whose text is not kept yet is left as it is. Whatever fails for one API, the others are planned.
/// </summary>
public sealed class PlanScoringsUseCase(IScorableContracts contracts, IScoringTaskRepository tasks, IKeptScoresGateway scores, TimeProvider clock)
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
        var task = ScoringTask.For(contract.Text, known, await scores.OfAsync(api.Name, cancellationToken), clock.GetUtcNow());
        if (!ReferenceEquals(task, known))
        {
            await tasks.WriteAsync(task, cancellationToken);
        }
    }
}
