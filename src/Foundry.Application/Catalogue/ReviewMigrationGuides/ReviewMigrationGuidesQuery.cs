using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the review of the migration guides of an API by its owner team (FR-304, FR-410, NFR-02): a guide proposed for
/// each breaking change of each version proposed the last pass kept, with its calls before and after in C# drawn from the
/// verified examples alone, and the review each one received; asked by a person whose identity names these teams.
/// </summary>
public sealed record ReviewMigrationGuidesQuery(ApiName Api, IReadOnlyList<TeamSpaceId> Teams);
