namespace Foundry.Domain.Design;

/// <summary>What a response carries: its media type and its optional body.</summary>
public sealed record Payload(MediaType MediaType, ExampleValue? Body)
{
    /// <summary>The same payload with the body field at <c>path</c> set to <c>value</c>.</summary>
    internal Payload WithBodyField(FieldPath path, ExampleValue value) => new(MediaType, Body?.Replaced(path, value));
}
