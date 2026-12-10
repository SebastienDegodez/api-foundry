namespace Foundry.Domain.Proposal;

/// <summary>
/// Domain event: a pull request opened that delivers this example (FR-104). A line of the team space's delivered
/// examples journal, append only, with the state « opened »; the pull request's location is what the follow-up asks the
/// forge about.
/// </summary>
public sealed record ExamplePullRequestOpened(DeliveredExample Example, PullRequestOpening Opening)
{
    internal DateTimeOffset OpenedAt()
    {
        return Opening.OpenedAt;
    }

    internal PullRequestAddress Address()
    {
        return Opening.Address();
    }

    internal PullRequestLocation PullRequest()
    {
        return Opening.PullRequest;
    }
}
