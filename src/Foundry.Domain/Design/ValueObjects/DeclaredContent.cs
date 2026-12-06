namespace Foundry.Domain.Design;

/// <summary>The content a response declares: its media type and its body.</summary>
public sealed record DeclaredContent(MediaType MediaType, BodySpecification Body)
{
    internal Payload NominalPayload(ExampleValues values) => new(MediaType, Body.NominalValue(values));
}
