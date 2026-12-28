using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Command: do the scorings that are due, and verify those done.</summary>
public sealed record RunScoringsCommand(PassId PassId);
