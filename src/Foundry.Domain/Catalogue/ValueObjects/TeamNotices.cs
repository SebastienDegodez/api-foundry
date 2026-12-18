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

    public IEnumerator<ConsumerNotice> GetEnumerator() => notices.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
