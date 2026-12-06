namespace Foundry.Domain.Design;

/// <summary>
/// The values a team space's traffic proposes to its dictionaries (E4.7): each proposable value its targets accept,
/// observed in at least <see cref="Threshold"/> exchanges, with the dictionary it is proposed to; the most observed
/// first, then by field and value.
/// </summary>
public sealed class DictionaryProposals
{
    public const int Threshold = 2;
    internal const int MostShown = 50;

    private readonly IReadOnlyList<DictionaryProposal> proposals;

    private DictionaryProposals(IEnumerable<DictionaryProposal> proposals)
    {
        this.proposals = [.. proposals];
    }

    /// <summary>The proposals of the values these exchanges carry.</summary>
    public static DictionaryProposals Of(IEnumerable<ExchangeBodies> exchanges, ProposalTargets targets)
    {
        var tally = new ObservedValueTally();
        foreach (TrafficValue value in exchanges.SelectMany(exchange => exchange.Values()).Where(value => value.IsProposable()))
        {
            Observe(tally, targets, value);
        }

        return new DictionaryProposals(tally.Counts().Where(count => count.Observations >= Threshold)
            .Select(count => targets.DictionaryFor(count.Value) is { } dictionary ? new DictionaryProposal(count, dictionary.File) : null)
            .OfType<DictionaryProposal>()
            .OrderBy(proposal => -proposal.Observations)
            .ThenBy(proposal => proposal.Value.Field, StringComparer.Ordinal)
            .ThenBy(proposal => proposal.Value.Value, StringComparer.Ordinal));
    }

    /// <summary>The first <see cref="MostShown"/> proposals.</summary>
    public IReadOnlyList<DictionaryProposal> Shown() => [.. proposals.Take(MostShown)];

    /// <summary>The proposal of this value; none when it is not proposed.</summary>
    public DictionaryProposal? Proposal(TrafficValue value) => proposals.FirstOrDefault(proposal => proposal.Value.Equals(value));

    private static void Observe(ObservedValueTally tally, ProposalTargets targets, TrafficValue value)
    {
        if (targets.DictionaryFor(value) is { } dictionary)
        {
            tally.Observe(dictionary, value);
        }
    }
}
