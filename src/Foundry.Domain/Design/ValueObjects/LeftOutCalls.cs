namespace Foundry.Domain.Design;

/// <summary>
/// The observed calls of a contract left out because their class came after the contract had the most classes it
/// keeps (E2.16): counted, so that the cut is said, never silent.
/// </summary>
internal sealed class LeftOutCalls
{
    private long count;

    internal void Add()
    {
        count++;
    }

    internal long Count => count;
}
