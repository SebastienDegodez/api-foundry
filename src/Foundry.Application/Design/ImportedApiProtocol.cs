namespace Foundry.Application.Design;

/// <summary>
/// How Microcks serves an imported API, as its service <c>type</c> tells (FR-101): REST (<c>REST</c>), Events
/// (<c>EVENT</c>, an AsyncAPI contract), GraphQL (<c>GRAPHQL</c>, a GraphQL schema) or gRPC (<c>GRPC</c>, a <c>.proto</c> file). The catalogue lists these four
/// only; every other reader of the imported APIs reads REST ones only.
/// </summary>
public enum ImportedApiProtocol
{
    Rest,
    Events,
    GraphQl,
    Grpc,
}
