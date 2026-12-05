using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A scalar field a contract declares for an operation, and the side of the call it is read from (E2.16): a parameter or
/// a property of the request body, a property of the response body.
/// </summary>
internal sealed record ObservedField(CallSide Side, RequestField Field)
{
    /// <summary>The value the call carries for this field, if it carries one.</summary>
    internal FieldReading ReadIn(ObservedValues values) =>
        Field.IsInBody()
            ? new FieldReading(this, values.Body(Side).At(Field.Path()))
            : new FieldReading(this, values.Parameter(Field.Path().Text()));

    /// <summary>The partition of a value this field took, or of its absence.</summary>
    internal FieldPartition PartitionOf(ExampleValue? value) =>
        Field.IsInBody() ? FieldPartition.Of(Field.Schema, value) : FieldPartition.OfText(Field.Schema, value);

    /// <summary>
    /// Where the field sits in an example: <c>request.parameters.name</c>, <c>request.body.quantity</c>,
    /// <c>response.body.size</c>.
    /// </summary>
    internal ValuePath Path() => Side.PathOf(Field);

    /// <summary>The note of a candidate whose value of this field the contract does not allow.</summary>
    internal ValueNote OutsideNote() => new(Path(), ValueNote.OutsideContract);

    /// <summary>Whether it is a property of the response body (E2.14).</summary>
    internal bool IsInResponse() => Side == CallSide.Response;

    /// <summary>The schema the contract declares for it.</summary>
    internal SchemaSpecification Schema() => Field.Schema;

    /// <summary>Whether it is a property of a body, request or response (E2.15).</summary>
    internal bool IsInBody() => Field.IsInBody();

    /// <summary>
    /// What the value resolution of PRD §9 is asked about for this field of that operation: its path, its name and its
    /// schema (E2.15).
    /// </summary>
    internal ValueField ValueField(OperationKey operation) => new(operation, Path(), Field.Path().Last(), Field.Schema, null);

    /// <summary>
    /// The candidate with this field set to that value, traced to its origin, in place of the value and the notes it had
    /// (E2.14, E2.15).
    /// </summary>
    internal Example Rewritten(Example candidate, ResolvedValue value) =>
        candidate.Rewritten(Side.Rewritten(candidate.Exchange(), Field.Path(), value.Value), new ValueTrace(Path(), value));
}
