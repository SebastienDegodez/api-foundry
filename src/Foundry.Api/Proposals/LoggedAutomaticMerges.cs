using Foundry.Application.Proposal;
using Foundry.Application.Shared;

namespace Foundry.Api.Proposals;

/// <summary>
/// The automatic merge log of the HTTP host: the proposal and the failure are structured arguments of the log entry, made
/// printable, never concatenated into its message.
/// </summary>
internal sealed partial class LoggedAutomaticMerges(ILogger<LoggedAutomaticMerges> logger) : IAutomaticMergeLog
{
    public void AwaitsNextRetry(string proposalId, string? failure) => LogAwaitsNextRetry(logger, Printable.Of(proposalId), Printable.Of(failure));

    [LoggerMessage(Level = LogLevel.Warning, Message = "The automatic merge of proposal {Proposal} awaits the next retry: {Failure}")]
    private static partial void LogAwaitsNextRetry(ILogger logger, string proposal, string failure);
}
