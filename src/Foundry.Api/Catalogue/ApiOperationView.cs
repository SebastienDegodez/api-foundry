using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The page of an API and of one of its operations as JSON (FR-103, FR-105, NFR-03): the card of the API, its name, its
/// version and its owner; <c>mockUrl</c>, the address of its mock in Microcks (<c>null</c> when Foundry knows no address of
/// Microcks); <c>verifiedAt</c>, the date of the last pass, and <c>stale</c>; <c>operations</c>, the operations of the
/// version in force, each with how the page names it, its key and its group; and <c>operation</c>, the operation asked
/// (<c>null</c> on the page of the API), with the fields of its request: name, place, type (kind, items, format, unit),
/// whether it is required and the rules of the contract; <c>traffic</c>, on the card and on the operation asked, the
/// traffic counted of them (EP-001-S11): numbers and dates only, never a value of the traffic, <c>null</c> while the last
/// pass kept no count.
/// </summary>
internal sealed record ApiOperationView(
    string Name,
    string Version,
    CatalogueOwnerView Owner,
    string? MockUrl,
    DateTimeOffset? VerifiedAt,
    bool Stale,
    IReadOnlyList<OperationSummaryViewModel> Operations,
    OperationPageView? Operation,
    ApiTrafficView? Traffic)
{
    public static ApiOperationView Of(ApiOperationViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, CatalogueOwnerView.Of(page.Owner), page.MockAddress, page.VerifiedAt, page.Stale,
            page.Operations, page.Operation is { } operation ? OperationPageView.Of(operation) : null, page.Traffic is { } traffic ? ApiTrafficView.Of(traffic) : null);
}

/// <summary>The operation asked, as JSON, with its trial on the mock of its API, none when Foundry knows no Microcks (EP-001-S08).</summary>
internal sealed record OperationPageView(
    string Operation, string Key, string? Group, IReadOnlyList<CatalogueField> Fields, OperationExamplesViewModel Examples, OperationTrafficView? Traffic,
    OperationTrialViewModel? Trial)
{
    public static OperationPageView Of(OperationPageViewModel operation) =>
        new(operation.Operation, operation.Key, operation.Group, operation.Fields, operation.Examples,
            operation.Traffic is { } traffic ? OperationTrafficView.Of(traffic) : null, operation.Trial);
}

/// <summary>The operations of the API observed, out of those of the version in force, dated, their age in whole minutes, as JSON.</summary>
internal sealed record ApiTrafficView(int Observed, int Operations, DateTimeOffset CountedAt, long AgeMinutes, bool Stale)
{
    public static ApiTrafficView Of(ApiTrafficViewModel traffic) =>
        new(traffic.Observed, traffic.Operations, traffic.CountedAt, (long)traffic.Age.TotalMinutes, traffic.Stale);
}

/// <summary>
/// The calls of the operation asked and of the fields of its request, dated, their age in whole minutes, and the services
/// seen calling it with their calls and the calls of no named caller (EP-003-S01), as JSON.
/// </summary>
internal sealed record OperationTrafficView(
    bool Observed,
    int Calls,
    DateTimeOffset CountedAt,
    long AgeMinutes,
    bool Stale,
    IReadOnlyList<FieldTrafficViewModel> Fields,
    IReadOnlyList<ConsumerTrafficViewModel> Consumers,
    int Unidentified)
{
    public static OperationTrafficView Of(OperationTrafficViewModel traffic) =>
        new(traffic.Observed, traffic.Calls, traffic.CountedAt, (long)traffic.Age.TotalMinutes, traffic.Stale, traffic.Fields, traffic.Consumers, traffic.Unidentified);
}

/// <summary>
/// The answer of the mock to a trial, as it is (FR-105, EP-001-S08): its status, whatever it is, its media type
/// (<c>null</c> when it gives none) and its body as text, unchanged; an envelope, so that a 404 of the mock is never read as
/// a refusal of Foundry.
/// </summary>
internal sealed record MockAnswerView(int Status, string? MediaType, string Body)
{
    public static MockAnswerView Of(MockAnswerViewModel answer) => new(answer.Status, answer.MediaType, answer.Body);
}
