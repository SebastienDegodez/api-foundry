using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One entry of the journal of the calendar of an API (FR-305, Q4): the date fixed or moved, the date it replaces, the owner
/// team that announced it and when. Appended, never rewritten.
/// </summary>
public sealed record ServiceEndAnnouncement(ServiceEndChange Change, AnnouncementTrace Trace)
{
    /// <summary>The date until which the version stays served, as this entry announces it.</summary>
    public DateOnly Until => Change.Until;

    /// <summary>The owner team that announced it.</summary>
    public TeamSpaceId Team => Trace.Team;

    /// <summary>When it was announced.</summary>
    public DateTimeOffset At => Trace.At;

    /// <summary>Whether this entry announces the date of this version.</summary>
    public bool Concerns(ApiVersion version) => Change.Concerns(version);
}
