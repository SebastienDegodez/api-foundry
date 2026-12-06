using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The retention log of the HTTP host (the Java <c>System.Logger</c> of <c>ForgetExpiredProposalsHandler</c>): the team
/// space and the failure are structured arguments of the log entry, never part of its message, and the failure is already
/// <c>Printable</c>, so a line break in either cannot forge a second entry.
/// </summary>
internal sealed partial class LoggedProposalRetention(ILogger<LoggedProposalRetention> logger) : IProposalRetentionLog
{
    public void NotForgotten(string teamSpaceId, string failure) => LogNotForgotten(logger, teamSpaceId, failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Proposals of team space {TeamSpace} not forgotten, left to the next round: {Failure}")]
    private static partial void LogNotForgotten(ILogger logger, string teamSpace, string failure);
}
