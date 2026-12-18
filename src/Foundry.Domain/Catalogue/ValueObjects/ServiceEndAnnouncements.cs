using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The journal of the dates until which the versions of an API stay served, first-class collection (FR-305, Q2, Q4): its
/// announcements in the order they were recorded.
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

    public IEnumerator<ServiceEndAnnouncement> GetEnumerator() => announcements.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
