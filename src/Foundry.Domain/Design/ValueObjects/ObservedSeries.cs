namespace Foundry.Domain.Design;

/// <summary>
/// The values one field took across the calls of a class, as far as Foundry keeps them (E2.14): the first, and whether
/// every later one equalled it.
/// </summary>
internal sealed record ObservedSeries(ExampleValue First, ValueStability Stability)
{
    internal static ObservedSeries Of(ExampleValue first) => new(first, ValueStability.Stable);

    internal ObservedSeries Next(ExampleValue value) => new(First, Stability.After(First, value));

    /// <summary>The same values told from that one.</summary>
    internal ObservedSeries From(ExampleValue value) => this with { First = value };

    /// <summary>The Microcks expression of a field that changed at every call within one form; none for any other.</summary>
    internal ExampleValue? Expression(SchemaSpecification schema) =>
        Stability == ValueStability.Unstable ? DynamicForm.Of(First).ExpressionOf(First, schema) : null;

    /// <summary>Whether its first value is one the sender masked (E2.15).</summary>
    internal bool IsMasked() => MaskedText.Masks(First);

    /// <summary>Whether its first value is a text that holds <c>{{</c>, a Microcks template opening (E2.14).</summary>
    internal bool HoldsTemplate() => First.IsText() && First.Text().Contains("{{", StringComparison.Ordinal);
}
