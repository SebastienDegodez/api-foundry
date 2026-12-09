namespace Foundry.Domain.Proposal;

/// <summary>An entry of the journal: the opening of a pull request for an example, and the state that pull request reached.</summary>
public sealed record ExampleDelivery(ExamplePullRequestOpened Opened, PullRequestState State)
{
    /// <summary>Whether the example counts as delivered: only once its pull request is merged.</summary>
    public bool Delivered()
    {
        return State.Delivers();
    }
}
