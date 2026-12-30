namespace Foundry.Domain.Design;

/// <summary>What a contract describes: calls that are answered (OpenAPI), messages that are sent (AsyncAPI), the queries and mutations of a GraphQL API, or the methods of a gRPC service.</summary>
public enum ContractKind
{
    Rest,
    Events,
    GraphQl,
    Grpc,
}
