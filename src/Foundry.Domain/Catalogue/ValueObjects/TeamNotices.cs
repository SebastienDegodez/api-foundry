using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>The notices kept for one team space, in the order they were kept, first-class collection (FR-303).</summary>
public sealed class TeamNotices : IEnumerable<ConsumerNotice>
{
    private readonly IReadOnlyList<ConsumerNotice> notices;

    private TeamNotices(IEnumerable<ConsumerNotice> notices)
    {
        this.notices = [.. notices];
    }

    public static TeamNotices None { get; } = new([]);

    public static TeamNotices Of(IEnumerable<ConsumerNotice> notices) => new(notices);

    /// <summary>
    /// Whether this notice tells nothing new (Q4): the last notice kept about the same proposal names the same operations. A
    /// new proposal of the version that touches other consumed operations is new.
    /// </summary>
    public bool HasNoticed(ConsumerNotice notice) =>
        notices.LastOrDefault(kept => kept.IsAbout(notice.Heading.Version.Proposal)) is { } last && notice.Repeats(last);

    /// <summary>The notices, the most recent first; of one date, the last kept first.</summary>
    public IEnumerable<ConsumerNotice> MostRecentFirst() => notices.Reverse().OrderByDescending(notice => notice.Heading.NoticedAt);

    public IEnumerator<ConsumerNotice> GetEnumerator() => notices.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
