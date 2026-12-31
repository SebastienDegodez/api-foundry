using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: whether the caller sees this API in the catalogue, asked before what a call wants to do with it (A5.2).</summary>
public sealed record CheckApiSeenQuery(ApiName Api);
