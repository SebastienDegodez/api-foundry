using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the teams migrated to the new version of an API, in its « Calendrier » panel (FR-305, FR-303).</summary>
public sealed record ReadTeamMigrationsQuery(ApiName Api);
