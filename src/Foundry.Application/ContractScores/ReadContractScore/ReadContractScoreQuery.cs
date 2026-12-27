using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Query: the last score of the contract of this API, as the person who asks may read it.</summary>
public sealed record ReadContractScoreQuery(ApiName Api);
