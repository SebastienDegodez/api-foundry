using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: one pass of the projection of the views of the partner companies (FR-601, Q4).</summary>
public sealed record ProjectPartnerCataloguesCommand(PassId PassId);
