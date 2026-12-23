using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// Forgets, at a fixed interval of the instance (<c>foundry.proposals.purge-interval</c>, ten minutes by default; zero or
/// less switches it off), the proposals older than their team space's retention (EP-008-S06 AC-03, EP-015, PRD §11
/// Données, H3): a hosted service. A round that fails is logged and the next one comes; the shutdown ends the wait. Every
/// replica runs it; forgetting a forgotten proposal does nothing.
/// </summary>
internal sealed partial class ExpiredProposalsPurge(Func<PassId, CancellationToken, Task> round, TimeSpan interval, TimeProvider clock, ILogger<ExpiredProposalsPurge> logger)
    : PeriodicRounds(round, interval, clock)
{
    protected override void Failed(Guid passId, string failure, string reason) => LogRoundFailed(logger, passId, failure, reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A round of the proposal purge failed ({PassId}): {Failure}: {Reason}")]
    private static partial void LogRoundFailed(ILogger logger, Guid passId, string failure, string reason);
}
