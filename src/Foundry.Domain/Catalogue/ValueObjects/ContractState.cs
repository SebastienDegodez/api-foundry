namespace Foundry.Domain.Catalogue;

/// <summary>
/// The state of the contract a person filters the catalogue by (FR-101, EP-001-S15, EP-001-S10): « sans contrat », the APIs
/// without contract, « contrat proposé », those whose proposed contract is in review or accepted, never rejected, or
/// « avec écarts », those whose contract / traffic divergences counted hold at least one the team did not accept.
/// </summary>
public sealed class ContractState
{
    private readonly Func<CatalogueEntry, bool> keeps;

    private ContractState(Func<CatalogueEntry, bool> keeps)
    {
        this.keeps = keeps;
    }

    /// <summary>Every state: an API with a contract or without, whatever its proposed contract and its divergences.</summary>
    public static ContractState Any => new(_ => true);

    /// <summary>« sans contrat »: every API without contract, whatever the review of its proposed contract.</summary>
    public static ContractState WithoutContract => new(entry => entry.Proposal is not null);

    /// <summary>« contrat proposé »: the APIs whose proposed contract is in review or accepted, never rejected.</summary>
    public static ContractState Proposed => new(entry => entry.Proposal?.IsUnderWay() == true);

    /// <summary>« avec écarts »: the APIs with at least one contract / traffic divergence counted and not accepted.</summary>
    public static ContractState WithDivergences => new(entry => entry.HasUnacceptedDivergences());

    /// <summary>Whether the entry is in this state.</summary>
    internal bool Keeps(CatalogueEntry entry) => keeps(entry);
}
