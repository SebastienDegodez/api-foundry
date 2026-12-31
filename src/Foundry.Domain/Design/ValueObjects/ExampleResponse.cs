namespace Foundry.Domain.Design;

/// <summary>
/// The response of an example: status as text, as APIExamples v1alpha1 requires, and its payload when the response declares
/// a content (null otherwise); an empty status for a message, which nothing answers.
/// </summary>
public sealed record ExampleResponse(string Status, Payload? Payload)
{
    /// <summary>Whether something answers: not for the example of a message.</summary>
    public bool Answers() => Status.Length > 0;

    /// <summary>The same response with the body field at <paramref name="path"/> set to <paramref name="value"/>.</summary>
    internal ExampleResponse WithBodyField(FieldPath path, ExampleValue value) =>
        new(Status, Payload?.WithBodyField(path, value));
}
