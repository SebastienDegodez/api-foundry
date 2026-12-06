namespace Foundry.Domain.Design;

/// <summary>What a response carries: its media type and its optional body (null when it has none).</summary>
public sealed record Payload(MediaType MediaType, ExampleValue? Body)
{
    /// <summary>The same payload with the body field at <paramref name="path"/> set to <paramref name="value"/>.</summary>
    internal Payload WithBodyField(FieldPath path, ExampleValue value) =>
        new(MediaType, Body?.Replaced(path, value));
}
