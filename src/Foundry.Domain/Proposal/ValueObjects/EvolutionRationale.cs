using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>Why a contract should evolve, and each change that makes it.</summary>
public sealed record EvolutionRationale(string Reason, ValueList<EvolutionChange> Changes);
