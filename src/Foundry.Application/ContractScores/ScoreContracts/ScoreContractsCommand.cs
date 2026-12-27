using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Command: score the contract of each API of the catalogue that changed since its last score, at a pass of the catalogue.</summary>
public sealed record ScoreContractsCommand(PassId PassId);
