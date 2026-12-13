namespace Foundry.Domain.Proposal;

/// <summary>
/// Domain event: the forge says a pull request of the delivered examples journal was merged or closed without a merge
/// (FR-104). One line for the pull request, appended once; the line of its opening is never rewritten.
/// </summary>
public sealed record PullRequestSettled(PullRequestAddress Address, PullRequestSettlement Settlement)
{
    internal bool Settles(PullRequestAddress pullRequest)
    {
        return Address == pullRequest;
    }

    internal PullRequestState State()
    {
        return Settlement.State;
    }

    internal DateTimeOffset SettledAt()
    {
        return Settlement.SettledAt;
    }
}
