using Foundry.Api.Shared;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The « Partenaires » tab of the page of an API, the kind of each opening written <c>opening</c>, <c>closing</c> or <c>dismissal</c>, that of
/// each mask <c>masking</c> or <c>lifting</c>.
/// </summary>
internal sealed record PartnerOpeningsView(
    string Api,
    bool Changeable,
    string? MissingRightIn,
    IReadOnlyList<PartnerCompanyOpeningViewModel> Companies,
    IReadOnlyList<PartnerDecisionView> Decisions,
    IReadOnlyList<PartnerMaskInForceView> Masks,
    IReadOnlyList<PartnerMaskDecisionView> MaskDecisions,
    IReadOnlyList<MaskableOperationViewModel> Maskable,
    int Withheld,
    int GuidesWithheld)
{
    public static PartnerOpeningsView Of(PartnerOpeningsViewModel openings) => new(
        openings.Api.Value, openings.Changeable, openings.MissingRightIn?.Value, openings.Companies,
        [.. openings.Decisions.Select(decision => new PartnerDecisionView(decision.By, decision.At, decision.Company, decision.CompanyName, KindOf(decision.Kind)))],
        [.. openings.Masks.Select(mask => new PartnerMaskInForceView(mask.Mask, StandingOf(mask.Standing)))],
        [.. openings.MaskDecisions.Select(PartnerMaskDecisionView.Of)],
        openings.Maskable,
        openings.Withheld,
        openings.GuidesWithheld);

    internal static string KindOf(PartnerDecisionKind kind) => kind switch
    {
        PartnerDecisionKind.Opening => "opening",
        PartnerDecisionKind.Dismissal => "dismissal",
        _ => "closing",
    };

    private static string StandingOf(PartnerMaskStanding standing) => standing switch
    {
        PartnerMaskStanding.Absent => "absent",
        PartnerMaskStanding.Required => "required",
        _ => "hiding",
    };
}

/// <summary>One decision of the journal of an API: who, when, which company, <c>opening</c>, <c>closing</c> or <c>dismissal</c>.</summary>
internal sealed record PartnerDecisionView(string By, DateTimeOffset At, string Company, string CompanyName, string Kind);

/// <summary>A mask in force: <c>hiding</c>, <c>absent</c> when the contract no longer holds its part, <c>required</c> when a request now needs its field.</summary>
internal sealed record PartnerMaskInForceView(PartnerMaskViewModel Mask, string Standing);

/// <summary>One masking or lifting of the journal: which API, who, when, <c>masking</c> or <c>lifting</c>, what.</summary>
internal sealed record PartnerMaskDecisionView(string Api, string By, DateTimeOffset At, string Kind, PartnerMaskViewModel Mask)
{
    public static PartnerMaskDecisionView Of(PartnerMaskDecisionViewModel decision) =>
        new(decision.Api.Value, decision.By, decision.At, decision.Kind == PartnerMaskKind.Masking ? "masking" : "lifting", decision.Mask);
}

/// <summary>The openings, the closings, the masks and the recette addresses (FR-502) of the APIs of a team space, for its decision journal.</summary>
internal sealed record TeamPartnerDecisionsView(
    IReadOnlyList<TeamPartnerDecisionView> Decisions, IReadOnlyList<PartnerMaskDecisionView> Masks, IReadOnlyList<TeamRecetteDecisionView> Recettes)
{
    public static TeamPartnerDecisionsView Of(TeamPartnerDecisionsViewModel decisions) => new(
        [.. decisions.Decisions.Select(decision => new TeamPartnerDecisionView(
            decision.Api.Value, decision.By, decision.At, decision.Company, decision.CompanyName, PartnerOpeningsView.KindOf(decision.Kind)))],
        [.. decisions.Masks.Select(PartnerMaskDecisionView.Of)],
        [.. decisions.Recettes.Select(decision => new TeamRecetteDecisionView(decision.Api.Value, decision.By, decision.At, decision.Declared ? "declaration" : "withdrawal"))]);
}

/// <summary>One of the decisions on a recette address: the API, who, when, <c>declaration</c> or <c>withdrawal</c>; the address is on the page of the API alone.</summary>
internal sealed record TeamRecetteDecisionView(string Api, string By, DateTimeOffset At, string Kind);

/// <summary>One of the openings, closings and dismissals: the API, who, when, which company, <c>opening</c>, <c>closing</c> or <c>dismissal</c>.</summary>
internal sealed record TeamPartnerDecisionView(string Api, string By, DateTimeOffset At, string Company, string CompanyName, string Kind);

/// <summary>What the search of the « Portail partenaires » found: the results shown, and how many it found.</summary>
internal sealed record PartnerSearchView(IReadOnlyList<PartnerSearchResultView> Results, int Total)
{
    public static PartnerSearchView Of(PartnerSearchViewModel found) => new(
        [.. found.Results.Select(result => new PartnerSearchResultView(
            CatalogueSearchView.KindOf(result.Kind), result.Api.Name, result.Api.Version, result.Api.VerifiedAt, result.Operation, result.Field))],
        found.Total);
}

/// <summary>A name found, <c>api</c>, <c>operation</c> or <c>field</c>: its API, and for the two others the operation, for a field its name.</summary>
internal sealed record PartnerSearchResultView(string Kind, string Name, string Version, DateTimeOffset VerifiedAt, string? Operation, string? Field);

/// <summary>
/// The body of a decision on a mask (FR-602): <c>{ "operation": "GET /payments/{id}", "field": { "place": "response", "status":
/// "200", "path": "internalRiskScore" }, "masked": true }</c>, or <c>"example": "…"</c>, or neither for the whole operation;
/// <c>masked</c> false lifts the mask.
/// </summary>
internal sealed record PartnerMaskBody(string? Operation, PartnerMaskedFieldBody? Field, string? Example, bool? Masked)
{
    /// <summary>What the body names; refused when it names no operation, or both a field and an example.</summary>
    public static MaskedPart PartOf(PartnerMaskBody? body)
    {
        var operation = new OperationKey(Written(body?.Operation, "operation"));
        return body switch
        {
            { Field: not null, Example: not null } => throw new MalformedRequestException("example"),
            { Field: { } field } => new MaskedField(operation, field.Spot()),
            { Example: { } example } => new MaskedExample(operation, Written(example, "example")),
            _ => new MaskedOperation(operation),
        };
    }

    public static PartnerMaskKind KindOf(PartnerMaskBody? body) => body?.Masked switch
    {
        true => PartnerMaskKind.Masking,
        false => PartnerMaskKind.Lifting,
        _ => throw new MalformedRequestException("masked"),
    };

    internal static string Written(string? text, string member) => string.IsNullOrWhiteSpace(text) ? throw new MalformedRequestException(member) : text;
}

/// <summary>A field at one place of its operation: <c>path</c>, <c>query</c>, <c>header</c>, <c>cookie</c> or <c>body</c>, or <c>response</c> with its status.</summary>
internal sealed record PartnerMaskedFieldBody(string? Place, string? Status, string? Path)
{
    public FieldSpot Spot() => new(
        Place == "response" ? MaskableField.PlaceOf(PartnerMaskBody.Written(Status, "status")) : PartnerMaskBody.Written(Place, "place"),
        PartnerMaskBody.Written(Path, "path"));
}
