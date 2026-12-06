namespace Foundry.Domain.Design;

/// <summary>
/// The values a value divergence names (E2.9): at most <see cref="MostValues"/> distinct values with their calls, in the
/// order first seen; the calls of further values and of withheld values counted.
/// </summary>
internal sealed class ValueTally
{
    internal const int MostValues = 5;

    private readonly OrderedDictionary<string, int> named = [];
    private readonly UnnamedValues unnamed = new();

    internal void Add(NamedValue value)
    {
        if (value.Json is { } json)
        {
            Name(json);
            return;
        }

        unnamed.Withhold();
    }

    internal IReadOnlyList<ValueCount> Named() => [.. named.Select(value => new ValueCount(value.Key, value.Value))];

    internal int Others() => unnamed.Others;

    internal int Withheld() => unnamed.Withheld;

    private void Name(string json)
    {
        if (named.ContainsKey(json) || named.Count < MostValues)
        {
            named[json] = named.GetValueOrDefault(json) + 1;
            return;
        }

        unnamed.Other();
    }
}
