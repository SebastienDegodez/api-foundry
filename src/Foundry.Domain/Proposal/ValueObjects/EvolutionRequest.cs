using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>What an agent asks: why, and each change of the contract.</summary>
public sealed record EvolutionRequest(string Reason, ValueList<ContractEdit> Edits);
