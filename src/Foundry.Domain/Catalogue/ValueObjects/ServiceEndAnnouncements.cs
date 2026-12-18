using System.Collections;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the dates until which the versions of an API stay served, first-class collection (FR-305, Q2, Q4): its
/// announcements in the order they were recorded; the last one of a version is the date in force.
/// </summary>
public sealed class ServiceEndAnnouncements : IEnumerable<ServiceEndAnnouncement>
{
    private readonly IReadOnlyList<ServiceEndAnnouncement> announcements;

    private ServiceEndAnnouncements(IEnumerable<ServiceEndAnnouncement> announcements)
    {
        this.announcements = [.. announcements];
    }

    /// <summary>Before the first announcement.</summary>
    public static ServiceEndAnnouncements None { get; } = new([]);

    /// <summary>These announcements, in the order they were recorded.</summary>
    public static ServiceEndAnnouncements Of(IEnumerable<ServiceEndAnnouncement> announcements) => new(announcements);

    /// <summary>The announcement in force for this version, the last one recorded; none before the first.</summary>
    public ServiceEndAnnouncement? Current(ApiVersion version) => announcements.LastOrDefault(announcement => announcement.Concerns(version));

    /// <summary>The date in force until which this version stays served, the last one recorded; none before the first.</summary>
    public DateOnly? Until(ApiVersion version) => Current(version)?.Until;

    /// <summary>
    /// What this journal decides about <paramref name="end"/>, announced on <paramref name="today"/> (Q2): a date in force
    /// already passed is not moved any more; a date before today is refused; the date in force again records nothing;
    /// any other date, the day itself included, is announced. No minimal delay.
    /// </summary>
    public ServiceEndVerdict Judge(ServiceEnd end, DateOnly today)
    {
        var current = Until(end.Version);
        if (current < today)
        {
            return ServiceEndVerdict.Passed;
        }

        if (end.Until < today)
        {
            return ServiceEndVerdict.InThePast;
        }

        return end.Until == current ? ServiceEndVerdict.Unchanged : ServiceEndVerdict.Announced;
    }

    /// <summary>The entry that announces <paramref name="end"/>, the date it replaces read from this journal (Q4).</summary>
    public ServiceEndAnnouncement Announce(ServiceEnd end, AnnouncementTrace trace) =>
        new(new ServiceEndChange(end, Until(end.Version)), trace);

    public IEnumerator<ServiceEndAnnouncement> GetEnumerator() => announcements.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
