using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Command: try again to score the last contract of this API, once every attempt failed.</summary>
public sealed record RestartScoringCommand(ScoringId Id, ApiName Api);
