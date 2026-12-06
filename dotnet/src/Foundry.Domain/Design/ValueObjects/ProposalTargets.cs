using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Where an observed value may be proposed (E4.7): the team's dictionaries, in file-name order, and the values discarded
/// for good. A value is proposed to the first dictionary that targets its field by the rule of rank 3 of PRD §9, unless
/// that dictionary holds it already or the value was discarded; a dictionary of credentials is never a target.
/// </summary>
public sealed class ProposalTargets
{
    private readonly IReadOnlyList<TargetDictionary> dictionaries;
    private readonly HashSet<TrafficValue> discarded;

    public ProposalTargets(IEnumerable<DictionaryFile> dictionaries, IEnumerable<TrafficValue> discarded)
    {
        this.dictionaries = [.. dictionaries.Where(HoldsNoCredential).Select(TargetDictionary.Of)];
        this.discarded = [.. discarded];
    }

    /// <summary>The dictionary this value is proposed to; none when it is not.</summary>
    internal DictionaryFile? DictionaryFor(TrafficValue value)
    {
        TargetDictionary? target = discarded.Contains(value) ? null : dictionaries.FirstOrDefault(dictionary => dictionary.Targets(value));
        return target is not null && !target.Holds(value) ? target.Dictionary : null;
    }

    /// <summary>
    /// A dictionary whose own field names a credential is never a target: a value of the traffic never reaches it,
    /// whatever the field it was observed in (§11 Données).
    /// </summary>
    private static bool HoldsNoCredential(DictionaryFile dictionary) => !new CredentialName(dictionary.Field).IsCredential();

    /// <summary>A dictionary and the values it holds, as written, looked up at once.</summary>
    private sealed record TargetDictionary(DictionaryFile Dictionary, IReadOnlySet<string> Held)
    {
        internal static TargetDictionary Of(DictionaryFile dictionary) => new(dictionary, dictionary.Entries.Values.ToHashSet(StringComparer.Ordinal));

        internal bool Targets(TrafficValue value) => Dictionary.TargetsName(value.Name());

        internal bool Holds(TrafficValue value) => Held.Contains(value.Value);
    }
}
