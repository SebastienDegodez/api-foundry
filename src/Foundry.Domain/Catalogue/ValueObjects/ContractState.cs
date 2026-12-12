namespace Foundry.Domain.Catalogue;

/// <summary>
/// The state of the contract a person filters the catalogue by (FR-101, EP-001-S15): « sans contrat », the APIs without
/// contract, or « contrat proposé », those whose proposed contract is in review or accepted, never rejected.
/// </summary>
public sealed class ContractState
{
    private ContractState()
    {
    }

    /// <summary>« sans contrat ».</summary>
    public static ContractState WithoutContract { get; } = new();

    /// <summary>« contrat proposé ».</summary>
    public static ContractState Proposed { get; } = new();
}
