using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Proposals;

/// <summary>
/// Asks the forge, at a fixed interval of the instance (<c>foundry.proposals.follow-up-interval</c>, ten minutes by
/// default; zero or less switches it off), how each pull request of the delivered examples journals still opened stands,
/// and keeps it merged or closed without a merge (FR-104): a hosted service. A round that fails is logged and the next one
/// comes; the shutdown ends the wait. Every replica runs it; a pull request settles once whatever the replica.
/// </summary>
internal sealed partial class OpenedPullRequestsFollowUp(Func<PassId, CancellationToken, Task> round, TimeSpan interval, TimeProvider clock, ILogger<OpenedPullRequestsFollowUp> logger)
    : PeriodicRounds(round, interval, clock)
{
    protected override void Failed(Guid passId, string failure, string reason) => LogRoundFailed(logger, passId, failure, reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A round of the follow-up of the opened pull requests failed ({PassId}): {Failure}: {Reason}")]
    private static partial void LogRoundFailed(ILogger logger, Guid passId, string failure, string reason);
}
