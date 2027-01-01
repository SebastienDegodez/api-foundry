using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>A contract and the edits placed in it: what it becomes, and how each change reads.</summary>
public sealed record ContractRevision(string Contract)
{
    public string Revised() => Contract;

    public ValueList<EvolutionChange> Changes() => new([new EvolutionChange(new ContractEdit(Contract, Contract), new ChangedPassage(0, new LineDifferences([])))]);
}
