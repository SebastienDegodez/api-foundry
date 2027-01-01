using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Refusal to close a pull request the team space did not open through Foundry, whoever opened it.</summary>
public sealed class PullRequestNotFoundException(TeamSpaceId teamSpace, PullRequestId pullRequest) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PullRequestNotFound";

    public TeamSpaceId TeamSpace { get; } = teamSpace;

    public PullRequestId PullRequest { get; } = pullRequest;
}
