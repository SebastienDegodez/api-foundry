namespace Foundry.Domain.Catalogue;

/// <summary>
/// The state of the contract a person filters the catalogue by (FR-101, EP-001-S15): « sans contrat », the APIs without
/// contract, or « contrat proposé », those whose proposed contract is in review or accepted, never rejected.
/// </summary>
public sealed class ContractState
{
    private readonly Func<ContractProposal?, bool> keeps;

    private ContractState(Func<ContractProposal?, bool> keeps)
    {
        this.keeps = keeps;
    }

    /// <summary>Every state: an API with a contract or without, whatever its proposed contract.</summary>
    public static ContractState Any { get; } = new(_ => true);

    /// <summary>« sans contrat »: every API without contract, whatever the review of its proposed contract.</summary>
    public static ContractState WithoutContract { get; } = new(proposal => proposal is not null);

    /// <summary>« contrat proposé »: the APIs whose proposed contract is in review or accepted, never rejected.</summary>
    public static ContractState Proposed { get; } = new(proposal => proposal?.IsUnderWay() == true);

    /// <summary>Whether the entry is in this state.</summary>
    internal bool Keeps(CatalogueEntry entry) => keeps(entry.Proposal);
}
