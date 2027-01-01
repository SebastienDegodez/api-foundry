using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The evolution of the contract of this API was accepted or rejected before: a decision is made once.</summary>
public sealed class EvolutionAlreadyDecidedException(ApiName api) : Exception(Reason)
{
    public const string Reason = "EvolutionAlreadyDecided";

    public ApiName Api { get; } = api;
}
