namespace Foundry.Domain.Design;

/// <summary>The values the examples of one operation already gave one of its path parameters, in one design (PRD §5).</summary>
internal sealed class TakenValues
{
    /// <summary>Each value taken, and whether a named example of the contract takes it: Microcks already serves that example on it.</summary>
    private readonly Dictionary<ExampleValue, bool> values = [];
    private IReadOnlyList<ResolvedValue>? drawnAgain;

    /// <summary>The same values, taken apart from these from now on.</summary>
    internal TakenValues Copy()
    {
        var copied = new TakenValues { drawnAgain = drawnAgain };
        foreach (var (value, served) in values)
        {
            copied.values[value] = served;
        }

        return copied;
    }

    /// <summary>Takes the value; whether no example had taken it yet.</summary>
    internal bool Take(ExampleValue value) => values.TryAdd(value, false);

    /// <summary>Takes the value a named example of the contract gives the parameter.</summary>
    internal void Serve(ExampleValue value) => values[value] = true;

    /// <summary>Whether a named example of the contract takes the value.</summary>
    internal bool Serves(ExampleValue value) => values.GetValueOrDefault(value);

    /// <summary>The values drawn again for the parameter, the same for each example: drawn the first time an example needs one, then kept.</summary>
    internal IReadOnlyList<ResolvedValue> DrawnAgain(IEnumerable<ResolvedValue> draws) => drawnAgain ??= [.. draws];
}
