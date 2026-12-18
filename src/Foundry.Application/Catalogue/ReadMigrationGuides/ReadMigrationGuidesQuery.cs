using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the migration guides published of an API, those its owner team accepted, for every signed-in person (FR-304).</summary>
public sealed record ReadMigrationGuidesQuery(ApiName Api);
