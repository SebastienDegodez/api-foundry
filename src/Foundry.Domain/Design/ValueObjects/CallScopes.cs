namespace Foundry.Domain.Design;

/// <summary>
/// What one call could be judged on (E2.9): the scopes it counts in, its status or an object of a side's body, and the
/// declared body fields it carries (FR-103); and what it did not read, a body or names never listed.
/// </summary>
internal sealed class CallScopes
{
    private readonly ReadPlaces read = new();
    private readonly UnreadCounts unread = new();

    internal void Judge(string scope) => read.Judge(scope);

    /// <summary>A declared body field the call carries.</summary>
    internal void MarkPresent(BodyFieldPlace field) => read.MarkPresent(field);

    internal void Unnamed(int count) => unread.Unnamed(count);

    internal void Unread() => unread.UnreadCall();

    /// <summary>These scopes and counts added to those of a part of the same call.</summary>
    internal void Keep(CallScopes other)
    {
        read.Keep(other.read);
        unread.Unnamed(other.UnnamedCount());
    }

    internal IReadOnlySet<string> Judged() => read.Judged();

    /// <summary>The declared body fields the call carries.</summary>
    internal IReadOnlySet<BodyFieldPlace> PresentFields() => read.PresentFields();

    internal int UnnamedCount() => unread.Names;

    /// <summary>Whether a body of the call was not read.</summary>
    internal bool PartlyUnread() => unread.Calls > 0;
}
