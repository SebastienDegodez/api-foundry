using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the owner team rejects the guide proposed for a breaking change of an API, which publishes nothing (FR-304);
/// asked by a person whose identity names these teams.
/// </summary>
public sealed record RejectMigrationGuideCommand(ApiName Api, MigrationGuideId Guide, IReadOnlyList<TeamSpaceId> Teams);
