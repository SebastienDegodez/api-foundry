namespace Foundry.Domain.Design;

/// <summary>
/// The observed calls of a contract left out because their class came after the contract had the most classes it
/// keeps (E2.16), and those of a GraphQL API whose class has the arguments of an earlier example (E2.3): counted, so that the cut is said, never silent.
/// </summary>
internal sealed class LeftOutCalls
{
    private long count;
    private long sameArguments;

    internal void Add()
    {
        count++;
    }

    internal void AddOfSameArguments(CallCount calls)
    {
        sameArguments += calls.Value;
    }

    internal long Count => count;

    internal long OfSameArguments => sameArguments;
}
