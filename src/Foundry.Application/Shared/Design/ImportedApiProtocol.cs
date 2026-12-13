namespace Foundry.Application.Shared.Design;

/// <summary>
/// How Microcks serves an imported API, as its service <c>type</c> tells (FR-101): REST (<c>REST</c>), Events
/// (<c>EVENT</c>, an AsyncAPI contract) or GraphQL (<c>GRAPHQL</c>, a GraphQL schema). The catalogue lists these three
/// only; every other reader of the imported APIs reads REST ones only.
/// </summary>
public enum ImportedApiProtocol
{
    Rest,
    Events,
    GraphQl,
}
