using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// A hosted service that runs a round at a fixed interval of the instance, the first one interval after the start; zero or
/// less switches it off. A round that fails is told (<see cref="Failed"/>) and the next one comes; the shutdown ends the wait.
/// </summary>
internal abstract class PeriodicRounds(Func<PassId, CancellationToken, Task> round, TimeSpan interval, TimeProvider clock) : BackgroundService
{
    /// <summary>Logs a round that failed, with the type of its failure and its message made printable.</summary>
    protected abstract void Failed(Guid passId, string failure, string reason);

    protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (interval <= TimeSpan.Zero)
        {
            return;
        }

        using var ticks = new PeriodicTimer(interval, clock);
        try
        {
            while (await ticks.WaitForNextTickAsync(stoppingToken))
            {
                await RunAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host is stopping.
        }
    }

    /// <summary>One round, as the timer runs it: a failure is logged, never thrown.</summary>
    private async Task RunAsync(CancellationToken stopping)
    {
        var pass = PassId.New();
        try
        {
            await round(pass, stopping);
        }
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException) && !(failed is OperationCanceledException && stopping.IsCancellationRequested))
        {
            Failed(pass.Value, failed.GetType().Name, Printable.Of(failed.Message));
        }
    }
}
