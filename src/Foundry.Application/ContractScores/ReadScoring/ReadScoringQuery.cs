using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Query: where the scoring of the last contract of this API stands, as the person who asks may read it.</summary>
public sealed record ReadScoringQuery(ApiName Api);
