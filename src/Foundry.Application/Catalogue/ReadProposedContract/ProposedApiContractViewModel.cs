using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model: the proposed contract of an API without contract, proposed and not verified (principle 1, FR-107): the API
/// with the version of its proposed contract, its owner, the dated review, and its shape, its operations with their fields
/// and types; never a value of the traffic, the reason of a decision nor who decided (NFR-02). Empty, with no API, for a
/// name the catalogue does not hold without contract.
/// </summary>
public sealed record ProposedApiContractViewModel(
    ApiIdentity? Api,
    ApiOwner? Owner,
    CatalogueProposalViewModel? Proposal,
    IReadOnlyList<ProposedApiOperationViewModel> Operations);

/// <summary>One operation of a proposed contract: its method, its path and its fields.</summary>
public sealed record ProposedApiOperationViewModel(string Method, string Path, IReadOnlyList<ProposedApiFieldViewModel> Fields);

/// <summary>One field of an operation: its place, its path, whether it is required and its types.</summary>
public sealed record ProposedApiFieldViewModel(string Place, string Path, bool Required, IReadOnlyList<string> Types);
