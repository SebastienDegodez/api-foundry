namespace Foundry.Domain.Design;

/// <summary>The divergences of one contract whose API has operations diverging (E2.9): the contract and its divergences.</summary>
public sealed record ApiFieldDivergences(FieldContract Contract, ContractDivergences Divergences);
