using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// Tries again, at a fixed interval of the instance (<c>foundry.automatic-merge.interval</c>, two minutes by default; zero or
/// less switches it off), every automatic merge awaiting its forge (E4.3): a hosted service. A round that fails is logged and
/// the next one comes; the shutdown ends the wait. Every replica retries the merges of the instance, one replica at a time
/// on each.
/// </summary>
internal sealed partial class AutomaticMergeRetries(Func<PassId, CancellationToken, Task> round, TimeSpan interval, TimeProvider clock, ILogger<AutomaticMergeRetries> logger)
    : PeriodicRounds(round, interval, clock)
{
    protected override void Failed(Guid passId, string failure, string reason) => LogRoundFailed(logger, passId, failure, reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A round of the retries of the automatic merges failed ({PassId}): {Failure}: {Reason}")]
    private static partial void LogRoundFailed(ILogger logger, Guid passId, string failure, string reason);
}
