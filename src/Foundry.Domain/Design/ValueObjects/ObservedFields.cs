using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The scalar fields a contract declares for an operation and one response status, in contract order: its parameters, its
/// request body's properties, then the properties of the response body of that status (E2.16).
/// </summary>
internal sealed class ObservedFields
{
    private readonly IReadOnlyList<ObservedField> fields;
    private readonly IReadOnlyList<ObservedField> required;

    /// <summary>These fields, and those of them a body always carries, its required properties.</summary>
    internal ObservedFields(IReadOnlyList<ObservedField> fields, IReadOnlyList<ObservedField> required)
    {
        this.fields = [.. fields];
        this.required = [.. required];
    }

    /// <summary>The same fields for a call that asked only for some of them: it never lacks the others.</summary>
    internal ObservedFields Asking(Func<ObservedField, bool> asked) => new(fields, [.. required.Where(asked)]);

    internal static ObservedFields None() => new([], []);

    /// <summary>
    /// The class of a call of that operation and response shape: one partition per field, and the value it gave each
    /// field, whose notes <c>OutsideContract</c> its candidate carries, a required property the body lacks included: a
    /// body of another root type than the object declared lacks them all.
    /// </summary>
    internal CaseReading Read(OperationKey operation, ResponseShape response, ObservedValues values)
    {
        FieldReadings readings = new(fields.Select(field => field.ReadIn(values)).ToList(), Required(values));
        return new CaseReading(new CaseKey(operation, new CaseSignature(response, readings.Partitions())), readings);
    }

    /// <summary>Where the bodies the call carries must hold a value: a body it does not carry is incomplete, never missing a field.</summary>
    private HashSet<ValuePath> Required(ObservedValues values) =>
        required.Where(field => values.Body(field.Side).Carried()).Select(field => field.Path()).ToHashSet();
}
