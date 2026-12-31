using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>One field a contract declares and the values it took across the calls of a class (E2.14, E2.15).</summary>
internal sealed record FieldVariation(ObservedField Field, ObservedSeries Series)
{
    // Stryker disable once String : exception message, read by no behaviour
    internal static FieldVariation Of(FieldReading reading) =>
        new(reading.Field, ObservedSeries.Of(reading.Value ?? throw new InvalidOperationException("No value present")));

    internal FieldVariation Next(FieldReading reading) =>
        new(Field, reading.Value is { } value ? Series.Next(value) : Series);

    /// <summary>The same field told from the value of that call.</summary>
    internal FieldVariation From(FieldReading reading) => this with { Series = Series.From(reading.Value!) };

    /// <summary>The Microcks expression of a response field that changed at every call within one form, none for any other field (E2.14).</summary>
    internal ResolvedValue? Expression() =>
        Field.IsInResponse() && Series.Expression(Field.Schema()) is { } expression
            ? new ResolvedValue(expression, ValueOrigin.MicrocksExpression())
            : null;

    /// <summary>Whether it is a body field whose first value the sender masked, a value its schema does not enumerate (E2.15).</summary>
    internal bool IsMasked() => Field.IsInBody() && HoldsMaskedValue();

    /// <summary>
    /// Whether its first value is one the sender masked, a value its schema does not enumerate, whatever the field: a body
    /// field, a path or a query parameter (E2.15).
    /// </summary>
    private bool HoldsMaskedValue() => Series.IsMasked() && !Field.Schema().Enumeration.Contains(First());

    /// <summary>Whether it is a field of the request, a parameter or a body field.</summary>
    internal bool IsInRequest() => !Field.IsInResponse();

    /// <summary>Whether it is a body field whose observed text holds <c>{{</c>, which Microcks would read as a template of its own.</summary>
    internal bool HoldsTemplate() => Field.IsInBody() && Series.HoldsTemplate();

    /// <summary>The candidate with this field noted <c>ObservedTemplate</c>.</summary>
    internal Example TemplateNoted(Example candidate) => candidate.Noted(new ValueNote(Path(), ValueNote.ObservedTemplate));

    /// <summary>
    /// The candidate with this masked field set to the value the resolution of PRD §9 gives it, or kept as received and
    /// noted <c>MaskedValueToComplete</c> when no rank gives one or there is no resolution: nothing is invented (E2.15).
    /// </summary>
    internal Example Unmasked(Example candidate, ResolvedValue? resolved) =>
        resolved is not null
            ? Field.Rewritten(candidate, resolved)
            : candidate.Noted(new ValueNote(Path(), ValueNote.MaskedValueToComplete));

    /// <summary>The value the resolution of PRD §9 gives this field, if a rank gives one.</summary>
    internal ResolvedValue? Resolved(Example candidate, ValueResolution? resolution) =>
        resolution?.Resolve(Field.ValueField(candidate.Operation()));

    /// <summary>
    /// Where it sits in a body, the same in the request and in the response (<c>customer.email</c>): the key of the value
    /// drawn once for it.
    /// </summary>
    internal FieldPath Place() => Field.Field.Path;

    internal ValuePath Path() => Field.Path();

    /// <summary>
    /// The candidate with the value it copied from the first call for this field traced to <c>traffic</c>, or to
    /// <c>traffic masked</c> when the sender masked it, a parameter as a body field, and no rank replaced it; a field the
    /// candidate traces already keeps its origin (E2.3, E2.15).
    /// </summary>
    internal Example Observed(Example candidate) =>
        candidate.TracedAs(Path(), First(), HoldsMaskedValue() ? ValueOrigin.Masked() : ValueOrigin.Observed());

    internal ExampleValue First() => Series.First;
}
