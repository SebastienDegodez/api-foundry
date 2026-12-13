namespace Foundry.Domain.Catalogue;

/// <summary>
/// Where the contract of an API of the catalogue stands (FR-102, FR-107): the state of the audit of its contract and, for an
/// API without contract deduced from traffic, its proposed contract; none for an API with a contract.
/// </summary>
public sealed record ContractStanding(CatalogueAudit Audit, ContractProposal? Proposal)
{
    /// <summary>An API with a contract, in this state of its audit.</summary>
    public static ContractStanding Audited(CatalogueAudit audit) => new(audit, null);
}
