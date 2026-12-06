namespace Foundry.Domain.Design;

/// <summary>
/// What one call could be judged on (E2.9): the scopes it counts in, its status or an object of a side's body; and what
/// it did not read, a body or names never listed.
/// </summary>
internal sealed class CallScopes
{
    private readonly HashSet<string> judged = [];
    private readonly UnreadCounts unread = new();

    internal void Judge(string scope) => judged.Add(scope);

    internal void Unnamed(int count) => unread.Unnamed(count);

    internal void Unread() => unread.UnreadCall();

    /// <summary>These scopes and counts added to those of a part of the same call.</summary>
    internal void Keep(CallScopes other)
    {
        judged.UnionWith(other.judged);
        unread.Unnamed(other.UnnamedCount());
    }

    internal IReadOnlySet<string> Judged() => judged.ToHashSet();

    internal int UnnamedCount() => unread.Names;

    /// <summary>Whether a body of the call was not read.</summary>
    internal bool PartlyUnread() => unread.Calls > 0;
}
