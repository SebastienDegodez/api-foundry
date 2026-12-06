namespace Foundry.Domain.Design;

/// <summary>
/// An operation the calls of a bound flow used and the contract does not document, with its calls and the statuses they
/// got (E2.18).
/// </summary>
public sealed record UndocumentedOperation(DecidedOperation Operation, ObservedStatuses Statuses)
{
    /// <summary>How many calls used it.</summary>
    public int Calls => Statuses.Calls;

    internal UndocumentedOperation Plus(UndocumentedOperation other) => new(Operation, Statuses.Plus(other.Statuses));
}
