using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// How a page of the catalogue judges its age (NFR-03): the staleness threshold of the instance and its clock, which the
/// pages read together.
/// </summary>
public sealed record CatalogueFreshness(StalenessThreshold Threshold, TimeProvider Clock);
