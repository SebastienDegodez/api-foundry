using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the recette address of an API, and the journal of the decisions that declared it (FR-502).</summary>
public sealed record ReadApiRecetteQuery(ApiName Api);
