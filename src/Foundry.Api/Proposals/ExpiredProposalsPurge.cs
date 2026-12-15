using Foundry.Application.Shared;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// Forgets, at a fixed interval of the instance (<c>foundry.proposals.purge-interval</c>, ten minutes by default; zero or
/// less switches it off), the proposals older than their team space's retention (EP-008-S06 AC-03, EP-015, PRD §11
/// Données, H3): a hosted service. A round that fails is logged and the next one comes; the shutdown ends the wait. Every
/// replica runs it; forgetting a forgotten proposal does nothing.
/// </summary>
internal sealed partial class ExpiredProposalsPurge(Func<PassId, CancellationToken, Task> round, TimeSpan interval, TimeProvider clock, ILogger<ExpiredProposalsPurge> logger) : BackgroundService
{

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        if (interval <= TimeSpan.Zero)
        {
            return;
        }

        using var ticks = new PeriodicTimer(interval, clock);
        try
        {
            while (await ticks.WaitForNextTickAsync(stopping))
            {
                await Purge(stopping);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The host is stopping.
        }
    }

    /// <summary>One round of the purge, as the timer runs it: a failure is logged, never thrown.</summary>
    internal async Task Purge(CancellationToken stopping)
    {
        var pass = PassId.New();
        try
        {
            await round(pass, stopping);
        }
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException) && !(failed is OperationCanceledException && stopping.IsCancellationRequested))
        {
            LogRoundFailed(logger, pass.Value, failed.GetType().Name, Printable.Of(failed.Message));
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A round of the proposal purge failed ({PassId}): {Failure}: {Reason}")]
    private static partial void LogRoundFailed(ILogger logger, Guid passId, string failure, string reason);
}
