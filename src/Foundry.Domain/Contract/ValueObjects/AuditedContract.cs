using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>Which contract was audited (E1.9): the API it names and where it comes from.</summary>
public sealed record AuditedContract(ApiIdentity Api, ContractOrigin Origin)
{
    /// <summary>The key of this contract in its team space: <c>microcks:Order API-1.3.yaml</c>, <c>git:openapi.yaml</c>.</summary>
    public string Key() => Origin.Key();
}
