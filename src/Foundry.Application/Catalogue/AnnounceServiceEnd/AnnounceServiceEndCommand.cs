using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the owner team of an API fixes, or moves, the date until which the version in force of its most recent
/// comparison stays served (FR-305); asked by a person whose identity names these teams, under an identifier the entry
/// point gives.
/// </summary>
public sealed record AnnounceServiceEndCommand(AnnouncementId Id, ApiName Api, ServiceEnd End, IReadOnlyList<TeamSpaceId> Teams);
