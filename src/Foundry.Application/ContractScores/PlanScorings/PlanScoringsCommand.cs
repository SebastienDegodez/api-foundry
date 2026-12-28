using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Command: bring the scorings to do up to the contracts of the catalogue, at a pass of it.</summary>
public sealed record PlanScoringsCommand(PassId PassId);
