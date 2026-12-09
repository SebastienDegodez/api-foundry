using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The delivered examples journal of a team space, read (FR-104): each opening is an entry, whose state is the settlement
/// of its pull request, else opened. A new pull request of the same example is a new entry; the former keeps its state.
/// </summary>
public sealed class ExampleDeliveries
{
    private readonly ValueList<ExamplePullRequestOpened> openings;
    private readonly ValueList<PullRequestSettled> settlements;

    public ExampleDeliveries(IEnumerable<ExamplePullRequestOpened> openings, IEnumerable<PullRequestSettled> settlements)
    {
        this.openings = [.. openings];
        this.settlements = [.. settlements];
    }

    /// <summary>Every entry, the most recent opening first; the entries of one pull request in the order they were kept.</summary>
    public IReadOnlyList<ExampleDelivery> Entries()
    {
        return [.. openings.OrderByDescending(opened => opened.Opening.OpenedAt)
            .Select(opened => new ExampleDelivery(opened, StateOf(opened.Opening.Address())))];
    }

    /// <summary>The pull requests still opened, each once, in the order they were opened.</summary>
    public IReadOnlyList<PullRequestLocation> OpenPullRequests()
    {
        return [.. openings.Where(opened => StateOf(opened.Opening.Address()) == PullRequestState.Opened)
            .Select(opened => opened.Opening.PullRequest).DistinctBy(location => location.Address())];
    }

    private PullRequestState StateOf(PullRequestAddress address)
    {
        return settlements.FirstOrDefault(settled => settled.Address == address)?.Settlement.State ?? PullRequestState.Opened;
    }
}
