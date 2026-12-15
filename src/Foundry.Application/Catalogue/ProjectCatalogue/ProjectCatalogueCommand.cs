using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: one pass of the catalogue projection (FR-101, FR-102).</summary>
public sealed record ProjectCatalogueCommand(PassId PassId);
