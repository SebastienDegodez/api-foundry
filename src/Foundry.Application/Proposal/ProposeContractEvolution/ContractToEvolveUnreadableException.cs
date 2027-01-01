using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The contract in force of this API cannot be read now.</summary>
public sealed class ContractToEvolveUnreadableException(ApiName api) : Exception(Reason)
{
    public const string Reason = "ContractToEvolveUnreadable";

    public ApiName Api { get; } = api;
}
