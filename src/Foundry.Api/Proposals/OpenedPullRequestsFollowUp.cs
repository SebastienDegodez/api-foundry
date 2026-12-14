using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// Asks the forge, at a fixed interval of the instance (<c>foundry.proposals.follow-up-interval</c>, ten minutes by
/// default; zero or less switches it off), how each pull request of the delivered examples journals still opened stands,
/// and keeps it merged or closed without a merge (FR-104): a hosted service. A round that fails is logged and the next one
/// comes; the shutdown ends the wait. Every replica runs it; a pull request settles once whatever the replica.
/// </summary>
internal sealed partial class OpenedPullRequestsFollowUp(Func<PassId, CancellationToken, Task> round, TimeSpan interval, TimeProvider clock, ILogger<OpenedPullRequestsFollowUp> logger)
    : BackgroundService
{
    private static readonly Func<ILogger, Guid, IDisposable?> PassScope = LoggerMessage.DefineScope<Guid>("Pass {PassId}");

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
                await Follow(stopping);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The host is stopping.
        }
    }

    /// <summary>One round of the follow-up, as the timer runs it: a failure is logged, never thrown.</summary>
    internal async Task Follow(CancellationToken stopping)
    {
        var pass = PassId.New();
        using var scope = PassScope(logger, pass.Value);
        try
        {
            await round(pass, stopping);
        }
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException) && !(failed is OperationCanceledException && stopping.IsCancellationRequested))
        {
            LogRoundFailed(logger, failed.GetType().Name, Printable.Of(failed.Message));
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A round of the follow-up of the opened pull requests failed: {Failure}: {Reason}")]
    private static partial void LogRoundFailed(ILogger logger, string failure, string reason);
}
