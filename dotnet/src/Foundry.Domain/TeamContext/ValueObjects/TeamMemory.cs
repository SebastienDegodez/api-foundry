using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// What a team space remembers of the values it learned while reviewing (E4.2, PRD H1): its confirmations and discards, in
/// journal order. A value is proposed for promotion once confirmed in <see cref="Confirmations.Required"/> proposals, as
/// long as it was never discarded and no memory file holds it yet; a discarded value is never proposed again.
/// </summary>
public sealed record TeamMemory(ValueList<MemoryEntry> Entries)
{
    /// <summary>The values proposed for promotion, the most confirmed first.</summary>
    public IReadOnlyList<MemoryProposal> Proposals(MemoryFiles promoted) =>
        [.. Counted()
            .Where(proposal => proposal.Confirmations.ReachThreshold())
            .Where(proposal => !Discards(proposal.Value))
            .Where(proposal => !promoted.Hold(proposal.Value))
            .OrderBy(proposal => -proposal.Confirmations.Count)
            .ThenBy(proposal => proposal.Value.Field.Name, StringComparer.Ordinal)
            .ThenBy(proposal => proposal.Value.Value.Text, StringComparer.Ordinal)];

    /// <summary>The proposal of this value; none when it is not proposed.</summary>
    public MemoryProposal? Proposal(LearnedValue value, MemoryFiles promoted) =>
        Proposals(promoted).FirstOrDefault(proposal => proposal.Value.Equals(value));

    /// <summary>
    /// The values discarded for good, each once, in journal order: the team memory and the values observed in traffic
    /// propose none of them (E4.2, E4.7).
    /// </summary>
    public IReadOnlyList<LearnedValue> Discarded() =>
        [.. Entries.Where(entry => entry.Is(MemoryVerdict.Discarded)).Select(entry => entry.Value).Distinct()];

    /// <summary>
    /// The entry a correction to this value in this proposal adds to the memory: one more confirmation; none when the
    /// team discarded the value for good (E4.2).
    /// </summary>
    public MemoryEntry? Confirm(LearnedValue value, string? proposal) => Discards(value) ? null : MemoryEntry.Confirmed(value, proposal);

    /// <summary>Whether this value was discarded for good.</summary>
    public bool Discards(LearnedValue value) =>
        Entries.Where(entry => entry.Is(MemoryVerdict.Discarded)).Select(entry => entry.Value).Any(value.Equals);

    /// <summary>Each confirmed value, in journal order of its first confirmation, with the number of proposals it was confirmed in.</summary>
    private IEnumerable<MemoryProposal> Counted() =>
        Entries.Where(entry => entry.Is(MemoryVerdict.Confirmed))
            .GroupBy(entry => entry.Value)
            .Select(group => new MemoryProposal(group.Key, new Confirmations(group.Select(entry => entry.Proposal).Distinct(StringComparer.Ordinal).Count())));
}
