using Foundry.Application.Shared;
using Foundry.Application.Proposal;

namespace Foundry.Api.Proposals;

/// <summary>
/// The follow-up log of the HTTP host: the team space, the pull request and the failure are structured arguments of the
/// log entry, never concatenated into its message; they arrive already <c>Printable</c> from the use case.
/// </summary>
internal sealed partial class LoggedPullRequestFollowUp(ILogger<LoggedPullRequestFollowUp> logger) : IPullRequestFollowUpLog
{
    public void NotFollowed(string teamSpaceId, string pullRequest, string failure) => LogNotFollowed(logger, teamSpaceId, pullRequest, failure);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Pull request {PullRequest} of team space {TeamSpace} not followed, left to the next round: {Failure}")]
    private static partial void LogNotFollowed(ILogger logger, string teamSpace, string pullRequest, string failure);
}
