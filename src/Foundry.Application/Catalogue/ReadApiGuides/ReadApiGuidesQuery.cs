using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the guides the owner team of an API wrote for it (PRD of the portal, §12).</summary>
public sealed record ReadApiGuidesQuery(ApiName Api);
