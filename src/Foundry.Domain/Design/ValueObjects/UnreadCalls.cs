namespace Foundry.Domain.Design;

/// <summary>How many calls of an API gave no example for one reason.</summary>
public sealed record UnreadCalls(UnreadReason Reason, long Calls)
{
    /// <summary>The calls counted by reason, the most frequent first.</summary>
    public static IReadOnlyList<UnreadCalls> Counted(IEnumerable<UnreadReason> reasons) =>
        [.. reasons.GroupBy(reason => reason).Select(same => new UnreadCalls(same.Key, same.LongCount())).OrderByDescending(unread => unread.Calls).ThenBy(unread => unread.Reason)];
}
