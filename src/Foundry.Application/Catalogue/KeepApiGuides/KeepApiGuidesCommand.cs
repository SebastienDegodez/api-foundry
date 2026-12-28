using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command of a pass of the catalogue: keep the guides the teams wrote beside the contracts of their APIs (PRD of the portal, §12).</summary>
public sealed record KeepApiGuidesCommand(PassId PassId);
