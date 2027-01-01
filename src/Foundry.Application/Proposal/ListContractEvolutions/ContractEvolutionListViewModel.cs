using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Read model: the evolutions proposed for the APIs of a team space, the most recent first.</summary>
public sealed record ContractEvolutionListViewModel(ValueList<ContractEvolutionViewModel> Evolutions);

/// <summary>Read model: one evolution as the team that owns the API reviews it: who proposes it and when, why, each change in its lines, where it stands and what was decided, if it was.</summary>
public sealed record ContractEvolutionViewModel(EvolutionId Id, FiledEvolution Filed, EvolutionSubject Subject, EvolutionState State, EvolutionDecision? Decision);
