namespace Foundry.Domain.Design;

/// <summary>
/// The response of an observed call: its status as text, as APIExamples v1alpha1 writes it, and its body, if the sender
/// recorded one.
/// </summary>
public sealed record ObservedResponse(string Status, ObservedBody? Body)
{
    /// <summary>Its status and the media type of its body, none without body (E2.16).</summary>
    internal ResponseShape Shape() => new(Status, Body?.MediaType);

    internal ExampleResponse Example() => new(Status, Body is { } observed ? new Payload(observed.MediaType, observed.Value()) : null);
}
