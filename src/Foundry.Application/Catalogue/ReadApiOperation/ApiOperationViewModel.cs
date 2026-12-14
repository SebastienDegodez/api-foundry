using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The page of an API of the catalogue as the last pass kept it (FR-103, FR-105, NFR-03): the card of the API (its name,
/// its version, its owner), the address of its mock in Microcks, none when Foundry knows no address of Microcks, the date
/// of its last verification and whether it is stale, the operations of the version in force, and the operation asked,
/// none when the page of the API is asked.
/// </summary>
public sealed record ApiOperationViewModel(
    ApiIdentity Api,
    ApiOwner Owner,
    string? MockAddress,
    DateTimeOffset? VerifiedAt,
    bool Stale,
    IReadOnlyList<OperationSummaryViewModel> Operations,
    OperationPageViewModel? Operation);

/// <summary>An operation of the version in force: how the page names it (its <c>operationId</c>, else its key), its key and its group.</summary>
public sealed record OperationSummaryViewModel(string Operation, string Key, string? Group);

/// <summary>The operation asked: how the page names it, its key, its group and the fields of its request.</summary>
public sealed record OperationPageViewModel(string Operation, string Key, string? Group, IReadOnlyList<DescribedField> Fields)
{
    /// <summary>Its examples delivered by a merged pull request: reviewed, then apart those the team's rule accepted (FR-104).</summary>
    public OperationExamplesViewModel Examples { get; init; } = OperationExamplesViewModel.None;
}
