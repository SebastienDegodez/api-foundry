using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The contract, once changed, is no longer a contract Foundry reads, or is the one of another API.</summary>
public sealed class EvolutionBreaksContractException(ApiName api) : Exception(Reason)
{
    public const string Reason = "EvolutionBreaksContract";

    public ApiName Api { get; } = api;
}
