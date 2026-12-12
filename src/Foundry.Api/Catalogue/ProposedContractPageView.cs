using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The proposed contract of an API without contract as JSON (EP-001-S15, FR-107): its <c>name</c>, the <c>version</c> of
/// its proposed contract, its <c>owner</c>, its <c>proposedContract</c> (the state of its review and its date) and its
/// <c>operations</c> (<c>method</c>, <c>path</c>, <c>fields</c> with <c>place</c>, <c>path</c>, <c>required</c>,
/// <c>types</c>): its shape only, never a value of the traffic, the reason of a decision nor who decided (NFR-02). For a
/// name the catalogue does not hold without contract, the name and the version are <c>null</c>, the operations empty, and
/// the owner and the review left out: the schema runner of Microcks reads no <c>null</c> object at the root of an answer.
/// </summary>
internal sealed record ProposedContractPageView(
    string? Name,
    string? Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CatalogueOwnerView? Owner,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CatalogueProposalView? ProposedContract,
    IReadOnlyList<ProposedApiOperationViewModel> Operations)
{
    public static ProposedContractPageView Of(ProposedApiContractViewModel contract) => new(
        contract.Api?.Name.Value, contract.Api?.Version.Value, contract.Owner is { } owner ? CatalogueOwnerView.Of(owner) : null,
        CatalogueProposalView.Of(contract.Proposal), contract.Operations);
}
