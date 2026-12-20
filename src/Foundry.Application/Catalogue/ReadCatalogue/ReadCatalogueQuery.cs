using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Query: the catalogue as the last pass of the projection read it, under the scope and the protocol the person chose
/// (FR-101, FR-102, NFR-03; any protocol when none) and the state of the contract they chose, none for every state
/// (EP-001-S15, EP-001-S10); they add up. The APIs come in the order chosen, by name when none is (EP-001-S19).
/// </summary>
public sealed record ReadCatalogueQuery(CatalogueScopeChoice Scope, ApiProtocol? Protocol, ContractState? State = null)
{
    /// <summary>The order of the APIs listed: by name, or by last verification.</summary>
    public CatalogueOrderChoice Order { get; init; }
}
