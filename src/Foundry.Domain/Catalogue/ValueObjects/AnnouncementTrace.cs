using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>Who announced a date of the calendar and when (FR-305, NFR-03): the owner team and the instant of its announcement.</summary>
public sealed record AnnouncementTrace(TeamSpaceId Team, DateTimeOffset At);
