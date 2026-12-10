namespace Foundry.Domain.Proposal;

/// <summary>Where and when a pull request was opened.</summary>
public sealed record PullRequestOpening(PullRequestLocation PullRequest, DateTimeOffset OpenedAt)
{
    /// <summary>The address of the pull request, as the forge gave it.</summary>
    public PullRequestAddress Address()
    {
        return new PullRequestAddress(PullRequest.Address().OriginalString);
    }
}
