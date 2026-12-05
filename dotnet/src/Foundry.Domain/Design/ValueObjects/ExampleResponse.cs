namespace Foundry.Domain.Design;

/// <summary>
/// The response of an example: status as text, as APIExamples v1alpha1 requires, and its payload when the response declares
/// a content (null otherwise).
/// </summary>
public sealed record ExampleResponse(string Status, Payload? Payload)
{
    /// <summary>The same response with the body field at <paramref name="path"/> set to <paramref name="value"/>.</summary>
    internal ExampleResponse WithBodyField(FieldPath path, ExampleValue value) =>
        new(Status, Payload?.WithBodyField(path, value));
}
