namespace Foundry.Domain.Design;

/// <summary>What a contract describes: calls that are answered (OpenAPI), messages that are sent (AsyncAPI), or the queries and mutations of a GraphQL API.</summary>
public enum ContractKind
{
    Rest,
    Events,
    GraphQl,
    Grpc,
}
