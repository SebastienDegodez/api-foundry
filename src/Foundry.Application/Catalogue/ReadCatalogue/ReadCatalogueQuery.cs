using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the catalogue as the last pass of the projection read it, under the filter the person chose (FR-101, FR-102,
/// NFR-03), and the state of its APIs they chose, none for every state (EP-001-S10); the filter and the state add up.
/// </summary>
public sealed record ReadCatalogueQuery(CatalogueFilter Filter, ApiState? State = null);
