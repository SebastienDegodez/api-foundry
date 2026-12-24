using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>A decision on the recette address of this API, among those of several APIs.</summary>
public sealed record ApiRecetteDecision(ApiName Api, RecetteDecision Decision);
