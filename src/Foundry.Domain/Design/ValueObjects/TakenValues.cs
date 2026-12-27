namespace Foundry.Domain.Design;

/// <summary>The values the examples of one operation already gave one of its path parameters, in one design (PRD §5).</summary>
internal sealed class TakenValues
{
    private readonly HashSet<ExampleValue> values = [];
    private RememberedDraws? drawnAgain;

    /// <summary>The same values, taken apart from these from now on.</summary>
    internal TakenValues Copy()
    {
        var copied = new TakenValues();
        copied.values.UnionWith(values);
        return copied;
    }

    /// <summary>Takes the value; whether no example had taken it yet.</summary>
    internal bool Take(ExampleValue value) => values.Add(value);

    /// <summary>The values drawn again for the parameter, the same for each example: drawn once, as far as one is asked for.</summary>
    internal IEnumerable<ResolvedValue> DrawnAgain(IEnumerable<ResolvedValue> draws) => (drawnAgain ??= new RememberedDraws(draws)).Values();
}
