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
        return [.. openings.OrderByDescending(opened => opened.OpenedAt())
            .Select(opened => new ExampleDelivery(opened, StateOf(opened.Address())))];
    }

    /// <summary>The pull requests still opened, each once, in the order they were opened.</summary>
    public IReadOnlyList<PullRequestLocation> OpenPullRequests()
    {
        return [.. openings.Where(opened => StateOf(opened.Address()) == PullRequestState.Opened)
            .Select(opened => opened.PullRequest()).DistinctBy(location => location.Address())];
    }

    /// <summary>
    /// Each delivery of an example a merged pull request made, with the instant of its merge (FR-102, FR-104): never an
    /// example of a pull request still open or closed without a merge.
    /// </summary>
    public IReadOnlyList<MergedExample> Merged()
    {
        return [.. openings.Select(opened => (opened, settled: settlements.FirstOrDefault(settled => settled.Settles(opened.Address()))))
            .Where(delivery => delivery.settled?.State() == PullRequestState.Merged)
            .Select(delivery => new MergedExample(delivery.opened, delivery.settled!.Settlement.SettledAt))];
    }

    private PullRequestState StateOf(PullRequestAddress address)
    {
        return settlements.FirstOrDefault(settled => settled.Settles(address))?.State() ?? PullRequestState.Opened;
    }
}
