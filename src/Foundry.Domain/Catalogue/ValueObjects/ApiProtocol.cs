namespace Foundry.Domain.Catalogue;

/// <summary>How an API of the catalogue is served: REST, Events (AsyncAPI) or GraphQL, named as Microcks types its services (FR-101).</summary>
public sealed record ApiProtocol(string Name)
{
    public static ApiProtocol Rest { get; } = new("REST");

    public static ApiProtocol Events { get; } = new("EVENT");

    public static ApiProtocol GraphQl { get; } = new("GRAPHQL");
}
