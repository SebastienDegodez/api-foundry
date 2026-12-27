using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>Query: what Foundry and Microcks add to this API, as the person who asks may read it.</summary>
public sealed record ReadContributionQuery(ApiName Api);
