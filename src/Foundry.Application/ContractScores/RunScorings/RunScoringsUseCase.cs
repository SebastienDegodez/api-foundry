using Foundry.Application.Shared;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>
/// Handles <see cref="RunScoringsCommand"/>, every minute and by one replica at a time: does the scorings that are due
/// (<see cref="ScoreHistory.After"/>), and verifies those done by reading again what is kept. A scoring made twice, by a stop of the host
/// between the score and its task, keeps the very same score. Whatever fails for one API, the others are scored, and the failures are
/// thrown together at the end. The score is apart from the audit: it reads no rule of a team.
/// </summary>
public sealed class RunScoringsUseCase(IScorableContracts contracts, IScoringTaskRepository tasks, IContractReadingsGateway readings, IScoreStoreGateway scores, TimeProvider clock)
{
    public async Task HandleAsync(RunScoringsCommand command, CancellationToken cancellationToken)
    {
        var apis = await contracts.ApisAsync(cancellationToken);
        var awaited = (await tasks.AmongAsync([.. apis.Select(api => api.Name)], cancellationToken))
            .Where(task => task.Progress.State is ScoringState.Done || task.IsDue(clock.GetUtcNow())).ToDictionary(task => task.Text.Api.Name);
        await EachApi.DoAsync(
            [.. apis.Where(api => awaited.ContainsKey(api.Name))],
            api => AdvanceAsync(api, awaited[api.Name], cancellationToken),
            (api, reason) => new ContractNotScoredException(api.Name, reason));
    }

    /// <summary>The task as the last contract and the score kept leave it, a contract that changed since included, then an attempt when one is due.</summary>
    private async Task AdvanceAsync(ApiIdentity api, ScoringTask known, CancellationToken cancellationToken)
    {
        var (text, content, kept) = await ReadAsync(api, known, cancellationToken);
        var task = ScoringTask.For(text, known, kept, clock.GetUtcNow());
        if (task.IsDue(clock.GetUtcNow()) && kept?.IsOfALaterGrid() is not true)
        {
            await AttemptAsync(task.Started(), content, kept, cancellationToken);
        }
        else if (!ReferenceEquals(task, known))
        {
            await tasks.WriteAsync(task, cancellationToken);
        }
    }

    /// <summary>The last contract, without content while its text is not there, and the score kept. A task that is due and cannot even be read spends an attempt, as one that cannot be scored.</summary>
    private async Task<(ScoredText Text, string? Content, ScoreHistory? Kept)> ReadAsync(ApiIdentity api, ScoringTask known, CancellationToken cancellationToken)
    {
        try
        {
            var contract = await contracts.ContractOfAsync(api, cancellationToken);
            return (contract?.Text ?? ScoredText.Awaited(api), contract?.Content, await scores.OfAsync(api.Name, cancellationToken));
        }
        catch (Exception unread) when (known.IsDue(clock.GetUtcNow()) && unread is not (OperationCanceledException or OutOfMemoryException))
        {
            await tasks.WriteAsync(known.Started().Missed(clock.GetUtcNow()), cancellationToken);
            throw;
        }
    }

    private async Task AttemptAsync(ScoringTask task, string? content, ScoreHistory? kept, CancellationToken cancellationToken)
    {
        await tasks.WriteAsync(task, cancellationToken);
        if (task.Progress.State is ScoringState.Failed)
        {
            return;
        }

        try
        {
            await ScoreAsync(new ScorableContract(task.Text, content ?? throw new ContractFlaw(null, null).Refusal()), kept, cancellationToken);
        }
        catch (Exception unscored) when (unscored is not (OperationCanceledException or OutOfMemoryException))
        {
            await tasks.WriteAsync(task.Missed(clock.GetUtcNow()), cancellationToken);
            throw;
        }

        await tasks.WriteAsync(task.Scored(), cancellationToken);
    }

    private async Task ScoreAsync(ScorableContract contract, ScoreHistory? kept, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var next = ScoreHistory.After(kept, contract.Text, () => readings.Read(contract.Content, cancellationToken), now);
        if (next is not null && !ReferenceEquals(next, kept))
        {
            await scores.WriteAsync(next, cancellationToken);
        }

        if (next?.IsUpToDate(contract.Text, now) is not true)
        {
            throw readings.Flaw(contract.Content).Refusal();
        }
    }
}
