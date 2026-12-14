using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The projector of the catalogue (FR-101, FR-102): a hosted service, after the model of
/// <see cref="Proposals.ExpiredProposalsPurge"/>, that runs a pass at start, then at a fixed interval of the instance
/// (<c>foundry.catalogue.projection-interval</c>, ten minutes by default; zero or less switches it off). A pass that fails
/// is logged, each of its failures when it gathers several (<see cref="AggregateException"/>), and the next one comes; the shutdown ends the wait. The pages never trigger a pass: they read what the last
/// one kept.
/// </summary>
internal sealed partial class CatalogueProjection(Func<PassId, CancellationToken, Task> pass, TimeSpan interval, TimeProvider clock, ILogger<CatalogueProjection> logger) : BackgroundService
{
    private static readonly Func<ILogger, Guid, IDisposable?> PassScope = LoggerMessage.DefineScope<Guid>("Pass {PassId}");

    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        if (interval <= TimeSpan.Zero)
        {
            return;
        }

        // The pass at start runs beside the start of the host, never before it.
        await Task.Yield();
        using var ticks = new PeriodicTimer(interval, clock);
        try
        {
            do
            {
                await ProjectAsync(stopping);
            }
            while (await ticks.WaitForNextTickAsync(stopping));
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The host is stopping.
        }
    }

    /// <summary>One pass of the projection, as the timer runs it: each failure is logged, never thrown.</summary>
    internal async Task ProjectAsync(CancellationToken stopping)
    {
        var id = PassId.New();
        using var scope = PassScope(logger, id.Value);
        try
        {
            await pass(id, stopping);
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
            // The host is stopping: the pass is not a failure.
            throw;
        }
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException))
        {
            foreach (var failure in failed is AggregateException all ? all.Flatten().InnerExceptions : [failed])
            {
                LogPassFailed(logger, failure.GetType().Name, Printable.Of(failure.Message));
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A pass of the catalogue projection failed: {Failure}: {Reason}")]
    private static partial void LogPassFailed(ILogger logger, string failure, string reason);
}
