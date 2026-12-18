namespace Foundry.Domain.Catalogue;

/// <summary>
/// One entry of the journal of the calendar of an API (FR-305, Q4): the date fixed or moved, the date it replaces, the owner
/// team that announced it and when. Appended, never rewritten.
/// </summary>
public sealed record ServiceEndAnnouncement(ServiceEndChange Change, AnnouncementTrace Trace)
{
    public ServiceEnd End => Change.End;
}
