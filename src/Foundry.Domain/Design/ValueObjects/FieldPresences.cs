namespace Foundry.Domain.Design;

/// <summary>The calls of an operation each declared body field appears in, in the order first seen (FR-103): never a value.</summary>
internal sealed class FieldPresences
{
    private readonly OrderedDictionary<DivergencePlace, CallCount> present = [];

    /// <summary>One more call carrying each of these fields.</summary>
    internal void Add(IEnumerable<DivergencePlace> fields)
    {
        foreach (var field in fields)
        {
            present[field] = present.TryGetValue(field, out var calls) ? calls.PlusOne() : CallCount.One();
        }
    }

    internal IReadOnlyList<KeyValuePair<DivergencePlace, CallCount>> Entries() => [.. present];
}
