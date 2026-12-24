using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model: the decisions that opened or closed an API of the team space to a partner company, the most recent first,
/// for its decision journal: « Inès a ouvert acme-payments à Lumen Bank · 2026-12-10 » (FR-601).
/// </summary>
public sealed record TeamPartnerDecisionsViewModel(IReadOnlyList<TeamPartnerDecisionViewModel> Decisions)
{
    /// <summary>What the team masked from the partners in its APIs, or lifted the mask of, the most recent first (FR-602).</summary>
    public IReadOnlyList<PartnerMaskDecisionViewModel> Masks { get; init; } = [];

    /// <summary>The recette addresses the team declared, changed or withdrew, the most recent first (FR-502).</summary>
    public IReadOnlyList<TeamRecetteDecisionViewModel> Recettes { get; init; } = [];
}

/// <summary>One decision on the recette address of an API: the API, who decided, when, and whether an address was declared or withdrawn; the address itself is on the page of the API alone.</summary>
public sealed record TeamRecetteDecisionViewModel(ApiName Api, string By, DateTimeOffset At, bool Declared)
{
    internal static TeamRecetteDecisionViewModel Of(ApiRecetteDecision decided) => new(
        decided.Api, decided.Decision.Trace.By.Person, decided.Decision.Trace.At, decided.Decision.Change.To is not null);
}

/// <summary>
/// One of them: the API, who decided, when, for which company (its name, its slug when the platform no longer declares it)
/// and whether it opened or closed the API.
/// </summary>
public sealed record TeamPartnerDecisionViewModel(ApiName Api, string By, DateTimeOffset At, string Company, string CompanyName, PartnerDecisionKind Kind);
