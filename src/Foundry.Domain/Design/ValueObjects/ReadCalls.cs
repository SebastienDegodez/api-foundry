namespace Foundry.Domain.Design;

/// <summary>How the calls of an operation read (E2.9, FR-103): the calls each declared body field appears in, and what was not read.</summary>
internal sealed class ReadCalls
{
    private readonly FieldPresences present = new();
    private readonly UnreadCounts unread = new();

    internal FieldPresences Present() => present;

    internal UnreadCounts Unread() => unread;
}
