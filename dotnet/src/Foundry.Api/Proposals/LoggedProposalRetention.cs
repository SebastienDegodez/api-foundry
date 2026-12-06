using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The retention log of the HTTP host (the Java <c>System.Logger</c> of <c>ForgetExpiredProposalsHandler</c>): the team
/// space and the failure are structured arguments of the log entry, never concatenated into its message. The failure
/// arrives already <c>Printable</c> from the use case; the team space is a <c>TeamSpaceId</c>, a slug of lower-case
/// letters, digits and hyphens that holds no control character, and is not escaped here.
/// </summary>
internal sealed partial class LoggedProposalRetention(ILogger<LoggedProposalRetention> logger) : IProposalRetentionLog
{
    public void NotForgotten(string teamSpaceId, string failure) => LogNotForgotten(logger, teamSpaceId, failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Proposals of team space {TeamSpace} not forgotten, left to the next round: {Failure}")]
    private static partial void LogNotForgotten(ILogger logger, string teamSpace, string failure);
}
