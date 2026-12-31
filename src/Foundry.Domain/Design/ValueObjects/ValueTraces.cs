using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The resolved values of one example with their origins, and the notes on its values, in the order the designer met
/// them (E1.8).
/// </summary>
public sealed record ValueTraces
{
    public ValueTraces(IEnumerable<ValueTrace> values, IEnumerable<ValueNote> notes)
    {
        Values = [.. values];
        Notes = [.. notes];
    }

    public ValueList<ValueTrace> Values { get; }

    public ValueList<ValueNote> Notes { get; }

    public static ValueTraces None() => new([], []);

    /// <summary>Its values but those at <paramref name="path"/> or within it, which the example does not keep; its notes unchanged.</summary>
    internal ValueTraces Without(ValuePath path) => new(Values.Where(trace => !trace.Path.IsWithin(path)), Notes);

    /// <summary>The same traces with <paramref name="trace"/> in place of the values and the notes at its path or within it (E2.14, E2.15).</summary>
    internal ValueTraces Traced(ValueTrace trace) =>
        new(
            Values.Where(value => !value.Path.IsWithin(trace.Path)).Append(trace),
            Notes.Where(note => !note.Path.IsWithin(trace.Path)));

    /// <summary>The same traces with <paramref name="trace"/> added after them, its notes kept: the value of a field nothing else traced (E2.3).</summary>
    internal ValueTraces Plus(ValueTrace trace) => new(Values.Append(trace), Notes);

    /// <summary>Whether a value at that path, or within it, is traced.</summary>
    internal bool Traces(ValuePath path) => Values.Any(trace => trace.Path.IsWithin(path));

    /// <summary>The same traces with these notes added.</summary>
    internal ValueTraces Noted(IEnumerable<ValueNote> added) => new(Values, Notes.Concat(added));

    /// <summary>The same values and notes at their places in the message the request stands for.</summary>
    internal ValueTraces InMessage() => At(path => path.InMessage());

    /// <summary>The same values and notes at their places in the call of GraphQL the exchange stands for.</summary>
    internal ValueTraces OfGraphQl(GraphQlQuery query) => At(path => path.InGraphQl(query));

    private ValueTraces At(Func<ValuePath, ValuePath> place) => new(
        Values.Select(trace => trace with { Path = place(trace.Path) }),
        Notes.Select(note => note with { Path = place(note.Path) }));

    /// <summary>Whether one of its values comes from the AI (E4.4).</summary>
    internal bool HoldsAiValue() => Values.Any(trace => trace.Origin().Rank == ValueRank.Ai);
}
