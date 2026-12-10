namespace Foundry.Domain.Design;

/// <summary>
/// The partition of one field's observed value, for <c>traffic.dedup v1</c> (E2.16): <c>absent</c> when the call does
/// not carry the field; the value itself for a value the schema enumerates, or a boolean; <c>valid</c> for any other
/// value the schema allows; <c>outside</c> for a value it does not allow: its type, its enumeration, its numeric
/// bounds. Traffic is untrusted: a contract's pattern and format are never run on an observed value, and a number
/// Foundry does not read safely (<see cref="ObservedNumber"/>) is outside any bound without being parsed. An enumerated
/// number is the declared value it equals (<c>1.0</c> is <c>1</c>).
/// </summary>
internal sealed record FieldPartition(string Text)
{
    // Stryker disable once String : the text of a partition is only compared, never shown, and no observed value is a bare empty text
    internal static readonly FieldPartition Absent = new("absent");
    internal static readonly FieldPartition Valid = new("valid");
    // Stryker disable once String : the text of a partition is only compared, never shown, and no observed value is a bare empty text
    internal static readonly FieldPartition Outside = new("outside");

    /// <summary>The partition of a value read from a JSON body.</summary>
    internal static FieldPartition Of(SchemaSpecification schema, ExampleValue? observed) =>
        observed is null ? Absent : Judged(schema, observed);

    /// <summary>
    /// The partition of a path or query value, a JSON string, read as its parameter's type reads it (<c>42</c> a
    /// number for an <c>integer</c>): a text that is no value of that type is outside.
    /// </summary>
    internal static FieldPartition OfText(SchemaSpecification schema, ExampleValue? observed)
    {
        if (observed is null)
        {
            return Absent;
        }

        return Typed(schema, observed) is { } json ? Judged(schema, json) : Outside;
    }

    /// <summary>
    /// Why a value read from a JSON body is outside its schema, the judgement above (E2.9): its type (<c>null</c>
    /// included), its numeric bounds, its enumeration; none when the schema allows it.
    /// </summary>
    internal static DivergenceRule? OutsideRule(SchemaSpecification schema, ExampleValue value)
    {
        if (!schema.Type.Admits(value))
        {
            return DivergenceRule.ValueOutsideType;
        }
        if (!WithinBounds(schema.Range, value))
        {
            return DivergenceRule.ValueOutsideBounds;
        }
        if (schema.Enumeration.Enumerates() && schema.Enumeration.Declared(value) is null)
        {
            return DivergenceRule.ValueOutsideEnum;
        }
        return null;
    }

    /// <summary>
    /// Why a path or query value, a JSON string, is outside its schema, read as its parameter's type reads it: a text
    /// that is no value of that type is outside its type.
    /// </summary>
    internal static DivergenceRule? OutsideTextRule(SchemaSpecification schema, ExampleValue text) =>
        Typed(schema, text) is { } json ? OutsideRule(schema, json) : DivergenceRule.ValueOutsideType;

    internal bool IsOutside() => Outside.Equals(this);

    private static ExampleValue? Typed(SchemaSpecification schema, ExampleValue text)
    {
        if (schema.IsText())
        {
            return text;
        }
        return schema.Type.Literal(text.Text()) is { } json ? new ExampleValue(json) : null;
    }

    private static FieldPartition Judged(SchemaSpecification schema, ExampleValue value)
    {
        if (OutsideRule(schema, value) is not null)
        {
            return Outside;
        }
        if (schema.Enumeration.Enumerates())
        {
            // Stryker disable once String : exception message, read by no behaviour
            return schema.Enumeration.Declared(value) is { } declared
                ? new FieldPartition(declared.Json)
                : throw new InvalidOperationException("No value present");
        }
        return schema.IsBoolean() ? new FieldPartition(value.Json) : Valid;
    }

    private static bool WithinBounds(NumericRange range, ExampleValue value)
    {
        if (!value.IsNumber() || (range.Minimum is null && range.Maximum is null))
        {
            return true;
        }
        return ObservedNumber.Of(value) is { } number && range.Admits(number);
    }
}
