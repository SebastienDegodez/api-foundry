using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The page of an API and of one of its operations as JSON (FR-103, FR-105, NFR-03): the card of the API, its name, its
/// version and its owner; <c>mockUrl</c>, the address of its mock in Microcks (<c>null</c> when Foundry knows no address of
/// Microcks); <c>verifiedAt</c>, the date of the last pass, and <c>stale</c>; <c>operations</c>, the operations of the
/// version in force, each with how the page names it, its key and its group; and <c>operation</c>, the operation asked
/// (<c>null</c> on the page of the API), with the fields of its request: name, place, type (kind, items, format, unit),
/// whether it is required and the rules of the contract. No value of the traffic, no example.
/// </summary>
internal sealed record ApiOperationView(
    string Name,
    string Version,
    CatalogueOwnerView Owner,
    string? MockUrl,
    DateTimeOffset? VerifiedAt,
    bool Stale,
    IReadOnlyList<OperationSummaryViewModel> Operations,
    OperationPageView? Operation)
{
    public static ApiOperationView Of(ApiOperationViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, CatalogueOwnerView.Of(page.Owner), page.MockAddress, page.VerifiedAt, page.Stale,
            page.Operations, page.Operation is { } operation ? new OperationPageView(operation.Operation, operation.Key, operation.Group, operation.Fields, operation.Examples) : null);
}

/// <summary>The operation asked, as JSON.</summary>
internal sealed record OperationPageView(string Operation, string Key, string? Group, IReadOnlyList<DescribedField> Fields, OperationExamplesViewModel Examples);
