namespace Foundry.Domain.Design;

/// <summary>The request of an example: its parameters and its optional body.</summary>
public sealed record ExampleRequest(ExampleParameters Parameters, ExampleValue? Body)
{
    /// <summary>The same request with the body field at <c>path</c> set to <c>value</c>.</summary>
    internal ExampleRequest WithBodyField(FieldPath path, ExampleValue value) => new(Parameters, Body?.Replaced(path, value));

    /// <summary>Whether its body sets <c>stream</c> to <c>true</c>.</summary>
    internal bool AsksForStream() =>
        Body is { } value && JsonMembers.Of(value.Json).Member(RequestSpecification.Stream) == "true";
}
