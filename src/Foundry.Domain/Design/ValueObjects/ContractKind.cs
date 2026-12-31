namespace Foundry.Domain.Design;

/// <summary>What a contract describes: calls that are answered (OpenAPI), or messages that are sent (AsyncAPI).</summary>
public enum ContractKind
{
    Rest,
    Events,
}
