namespace Foundry.Domain.Design;

/// <summary>The accepted AI answers of a design's gaps, by field address, each with its origin (E4.5, E4.1).</summary>
internal sealed class GapAnswers
{
    private readonly Dictionary<FieldAddress, ResolvedValue> values;

    internal GapAnswers(IEnumerable<KeyValuePair<FieldAddress, ResolvedValue>> answers)
    {
        values = answers.ToDictionary(answer => answer.Key, answer => answer.Value);
    }

    internal int Count() => values.Count;

    /// <summary>The answer for that field; null when there is none.</summary>
    internal ResolvedValue? Of(FieldAddress address) => values.TryGetValue(address, out var answer) ? answer : null;
}
