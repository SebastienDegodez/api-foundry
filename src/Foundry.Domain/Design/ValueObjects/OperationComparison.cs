namespace Foundry.Domain.Design;

/// <summary>
/// The comparison of one operation with the calls that reached it, each read once (E2.9): a call whose body is too large
/// or malformed is counted unread, what it shows besides that body kept; a call whose reading fails otherwise is counted
/// unread, never failing the list (§11 Données).
/// </summary>
internal sealed class OperationComparison
{
    private readonly ContractOperation operation;
    private readonly OperationTally tally = new();

    internal OperationComparison(ContractOperation operation)
    {
        this.operation = operation;
    }

    internal void Compare(ComparedCall call, OperationMatch match)
    {
        tally.Observe();
        try
        {
            tally.Keep(new CallComparison(operation.Specification, match).Compare(call.Call, call.Trail), call.Trail.Trace);
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        {
            tally.Unread();
        }
    }

    internal OperationTally Tally() => tally;

    internal DivergentOperation Divergent() => new(operation.Operation, tally);

    /// <summary>The counts of the operation's calls (FR-102, FR-103).</summary>
    internal ApiTrafficCounts Counts() => tally.Counts(operation.Operation);
}
