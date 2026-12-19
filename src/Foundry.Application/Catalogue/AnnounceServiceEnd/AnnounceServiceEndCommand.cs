using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Command: the owner team of an API fixes, or moves, the date until which the version in force of its most recent
/// comparison stays served (FR-305); the teams of the person read by the use case, under an identifier the entry
/// point gives.
/// </summary>
public sealed record AnnounceServiceEndCommand(AnnouncementId Id, ApiName Api, ServiceEnd End);
