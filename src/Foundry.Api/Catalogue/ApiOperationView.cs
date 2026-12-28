using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The page of an API and of one of its operations as JSON (FR-103, FR-105, NFR-03): the card of the API, its name, its
/// version and its owner; <c>mockUrl</c>, the address of its mock in Microcks (<c>null</c> when Foundry knows no address of
/// Microcks); <c>verifiedAt</c>, the date of the last pass, and <c>stale</c>; <c>operations</c>, the operations of the
/// version in force, each with how the page names it, its key, its group and the name, the place and the requirement of each
/// field of its request (FR-501); and <c>operation</c>, the operation asked
/// (<c>null</c> on the page of the API), with the fields of its request: name, place, type (kind, items, format, unit),
/// whether it is required and the rules of the contract; <c>traffic</c>, on the card and on the operation asked, the
/// traffic counted of them (EP-001-S11): numbers and dates only, never a value of the traffic, <c>null</c> while the last
/// pass kept no count. The page of an API by tabs (EP-001-S24): <c>protocol</c>, how Microcks serves it; <c>audit</c>, the
/// dated summary of its last audit, never its detail; <c>divergences</c>, its contract / traffic divergences, dated, and
/// those of each operation; <c>examples</c>, the examples delivered of each operation that has one. Its card
/// (EP-001-S23): <c>repository</c>, the bound repository that carries its contract, <c>null</c> when Foundry knows none.
/// <c>importedAt</c>, when Microcks imported it. An API no team owns gives its name, its version, its protocol and that date, and
/// nothing else (A4.2).
/// </summary>
internal sealed record ApiOperationView(
    string Name,
    string Version,
    CatalogueOwnerView Owner,
    string? MockUrl,
    DateTimeOffset? VerifiedAt,
    bool Stale,
    IReadOnlyList<OperationOutlineViewModel> Operations,
    OperationPageView? Operation,
    ApiTrafficView? Traffic)
{
    public string Protocol { get; init; } = string.Empty;

    public DateTimeOffset? ImportedAt { get; init; }

    public CatalogueAuditViewModel? Audit { get; init; }

    public ApiDivergencesView? Divergences { get; init; }

    public IReadOnlyList<ApiOperationExamplesViewModel> Examples { get; init; } = [];

    public string? Repository { get; init; }

    /// <summary>Whether <c>GET /api/portal/apis/{name}/contract</c> gives its contract in force (P1.3).</summary>
    public bool Downloadable { get; init; }

    public static ApiOperationView Of(ApiOperationViewModel page) =>
        new(page.Api.Name.Value, page.Api.Version.Value, CatalogueOwnerView.Of(page.Owner), page.MockAddress, page.VerifiedAt, page.Stale,
            page.Operations, page.Operation is { } operation ? OperationPageView.Of(operation) : null, page.Traffic is { } traffic ? ApiTrafficView.Of(traffic) : null)
        {
            Protocol = page.Protocol,
            ImportedAt = page.ImportedAt,
            Audit = page.Audit,
            Divergences = ApiDivergencesView.Of(page.Divergences),
            Examples = page.Examples,
            Repository = page.Repository,
            Downloadable = page.Downloadable,
        };
}

/// <summary>The divergences of the API, dated, its age in whole minutes, and those of each operation, as JSON (EP-001-S24).</summary>
internal sealed record ApiDivergencesView(CatalogueDivergencesView Api, IReadOnlyList<OperationDivergencesViewModel> Operations)
{
    public static ApiDivergencesView Of(ApiDivergencesViewModel divergences) => new(CatalogueDivergencesView.Of(divergences.Api), divergences.Operations);
}

/// <summary>The operation asked, as JSON.</summary>
internal sealed record OperationPageView(
    string Operation, string Key, string? Group, IReadOnlyList<CatalogueField> Fields, OperationExamplesViewModel Examples, OperationTrafficView? Traffic)
{
    /// <summary>What the contract says of the operation, as written; <c>null</c> when it says nothing (EP-001-S18).</summary>
    public string? Description { get; init; }

    /// <summary>The statuses of the responses the contract declares, as written (<c>422</c>, <c>4XX</c>, <c>default</c>) (FR-503); <c>null</c> while the last pass kept none of them.</summary>
    public IReadOnlyList<string>? Responses { get; init; }

    /// <summary>
    /// What each of these responses carries: its <c>status</c>, its <c>description</c>, whether Foundry could read it in the contract
    /// (<c>readable</c>), the <c>type</c> of its content (<c>null</c> when it is declared without content) and its <c>fields</c>, those of
    /// one item when it is a list; <c>null</c> while the last pass kept nothing of it.
    /// </summary>
    public IReadOnlyList<OperationAnswerViewModel>? Answers { get; init; }

    /// <summary>
    /// The accesses that open the operation, any of them, as the contract declares them (<c>http bearer</c>, <c>apiKey header X-Api-Key</c>):
    /// how <c>foundry call --target recette</c> sends the secret of the person (FR-502); empty when it declares none, <c>null</c>
    /// while the last pass kept none of them.
    /// </summary>
    public IReadOnlyList<string>? Security { get; init; }

    /// <summary>Whether the operation also opens without any of these accesses: the contract lists one that asks for nothing.</summary>
    public bool SecurityOptional { get; init; }

    /// <summary>Whether what the contract says of its fields waits for the next pass; left out once it was read.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitsMeanings { get; init; }

    /// <summary>The address of the operation in the console of Microcks (P1.4); left out when Foundry knows no Microcks.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MicrocksUrl { get; init; }

    /// <summary>The trial of the operation on its mock (EP-001-S08); <c>null</c> when Foundry knows no Microcks.</summary>
    public OperationTrialViewModel? Trial { get; init; }

    /// <summary>
    /// The fields the version in force added to its request, with that version (EP-001-S23); <c>null</c> when it added none,
    /// or when Foundry keeps no comparison that delivered it.
    /// </summary>
    public AddedFieldsViewModel? Added { get; init; }

    public static OperationPageView Of(OperationPageViewModel operation) =>
        new(operation.Operation, operation.Key, operation.Group, operation.Fields, operation.Examples,
            operation.Traffic is { } traffic ? OperationTrafficView.Of(traffic) : null)
        { Description = operation.Description, Responses = operation.Responses, Answers = operation.Answers, Security = operation.Security, SecurityOptional = operation.SecurityOptional, AwaitsMeanings = operation.AwaitsMeanings, MicrocksUrl = operation.MicrocksUrl, Trial = operation.Trial, Added = operation.Added };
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
