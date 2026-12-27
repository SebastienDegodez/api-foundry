using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Command: score the contract of this API as it is imported now, without waiting for the next pass of the catalogue.</summary>
public sealed record ScoreContractCommand(ScoringId Id, ApiName Api);
