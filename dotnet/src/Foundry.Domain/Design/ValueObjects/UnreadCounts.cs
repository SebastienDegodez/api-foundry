namespace Foundry.Domain.Design;

/// <summary>
/// What the comparison of an operation did not read (E2.9, §11 Données): the calls whose body is too large or whose
/// reading failed, and the names never listed.
/// </summary>
internal sealed class UnreadCounts
{
    private int calls;
    private int names;

    internal void UnreadCall()
    {
        calls++;
    }

    internal void Unnamed(int count)
    {
        names += count;
    }

    internal int Calls => calls;

    internal int Names => names;
}
