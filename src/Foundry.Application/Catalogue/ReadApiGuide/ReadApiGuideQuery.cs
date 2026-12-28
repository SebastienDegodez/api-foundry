using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: one guide of an API, called by its file or by its title (PRD of the portal, §12).</summary>
public sealed record ReadApiGuideQuery(ApiName Api, string Guide);
