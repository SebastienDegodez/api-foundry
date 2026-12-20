using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: who may read an API, and the journal of the decisions that chose it (A5.2, principle 7).</summary>
public sealed record ReadApiVisibilityQuery(ApiName Api);
