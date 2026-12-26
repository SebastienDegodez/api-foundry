using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: the pipelines trusted with the contract of this API (EP-007), for its page.</summary>
public sealed record ReadApiPipelinesQuery(ApiName Api);
