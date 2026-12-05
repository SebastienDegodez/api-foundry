namespace Foundry.Domain.Contract;

/// <summary>The body of an outline: the operations and the facts (E1.9).</summary>
public sealed record OutlineBody(OperationOutlines Operations, OutlineFacts Facts)
{
    /// <summary>A body without mark.</summary>
    public OutlineBody(OperationOutlines operations, ContractTerms terms)
        : this(operations, new OutlineFacts(terms, ContractMarks.None()))
    {
    }
}
