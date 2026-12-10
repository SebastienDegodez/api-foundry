using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The operations of a proposed contract, in the order the consolidation gave them.</summary>
public sealed record ProposedOperations
{
    private readonly ValueList<ProposedOperation> operations;

    public ProposedOperations(IEnumerable<ProposedOperation> operations)
    {
        this.operations = [.. operations];
    }

    /// <summary>Each operation as the reader shows or keeps it, in order.</summary>
    public IReadOnlyList<TView> Map<TView>(Func<ProposedOperation, TView> view)
    {
        return [.. operations.Select(view)];
    }
}
