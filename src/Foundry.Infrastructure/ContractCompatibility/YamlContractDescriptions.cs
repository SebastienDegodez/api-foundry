// Skeleton of the red acceptance tests (EP-001-S04): DELIVER gives it its behaviour and removes this pragma.
#pragma warning disable CS9113, CA1822
using Foundry.Application.Shared.Contract;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// Reads the operations of an OpenAPI 3.x contract (FR-103, anti-corruption layer): for each operation, the fields of its
/// request, their types and the rules the contract gives them.
/// </summary>
public sealed class YamlContractDescriptions : IContractDescriptions
{
    public ContractDescription Operations(string content) => new([]);
}
