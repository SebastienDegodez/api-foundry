using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The delivered examples journal of a team space, read (FR-104): each opening is an entry, whose state is the settlement
/// of its pull request, else opened. A new pull request of the same example is a new entry; the former keeps its state.
/// </summary>
public sealed class ExampleDeliveries
{
    private readonly Lines lines;

    public ExampleDeliveries(IEnumerable<ExamplePullRequestOpened> openings, IEnumerable<PullRequestSettled> settlements)
    {
        lines = new Lines([.. openings], [.. settlements]);
    }

    private ExampleDeliveries(Lines lines)
    {
        this.lines = lines;
    }

    /// <summary>
    /// Whether every line of the journal was read. When it was not, a delivery or the settlement of one may be missing: nobody
    /// can tell from these deliveries that an example was not reviewed.
    /// </summary>
    public bool ReadWhole { get; private init; } = true;

    /// <summary>The same deliveries, some line of the journal left unread.</summary>
    public ExampleDeliveries ReadInPart()
    {
        return new ExampleDeliveries(lines) { ReadWhole = false };
    }

    /// <summary>Every entry, the most recent opening first; the entries of one pull request in the order they were kept.</summary>
    public IReadOnlyList<ExampleDelivery> Entries()
    {
        return [.. lines.Openings.OrderByDescending(opened => opened.OpenedAt())
            .Select(opened => new ExampleDelivery(opened, StateOf(opened.Address())))];
    }

    /// <summary>The pull requests still opened, each once, in the order they were opened.</summary>
    public IReadOnlyList<PullRequestLocation> OpenPullRequests()
    {
        return [.. lines.Openings.Where(opened => StateOf(opened.Address()) == PullRequestState.Opened)
            .Select(opened => opened.PullRequest()).DistinctBy(location => location.Address())];
    }

    /// <summary>
    /// Each delivery of an example a merged pull request made, with the instant of its merge (FR-102, FR-104): never an
    /// example of a pull request still open or closed without a merge.
    /// </summary>
    public IReadOnlyList<MergedExample> Merged()
    {
        return [.. lines.Openings.Select(opened => (opened, settled: lines.Settlements.FirstOrDefault(settled => settled.Settles(opened.Address()))))
            .Where(delivery => delivery.settled?.State() == PullRequestState.Merged)
            .Select(delivery => new MergedExample(delivery.opened, delivery.settled!.SettledAt()))];
    }

    private PullRequestState StateOf(PullRequestAddress address)
    {
        return lines.Settlements.FirstOrDefault(settled => settled.Settles(address))?.State() ?? PullRequestState.Opened;
    }

    /// <summary>What the lines read tell: the openings and the settlements, each in their order.</summary>
    private sealed record Lines(ValueList<ExamplePullRequestOpened> Openings, ValueList<PullRequestSettled> Settlements);
}
