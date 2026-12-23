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
}

/// <summary>
/// One of them: the API, who decided, when, for which company (its name, its slug when the platform no longer declares it)
/// and whether it opened or closed the API.
/// </summary>
public sealed record TeamPartnerDecisionViewModel(ApiName Api, string By, DateTimeOffset At, string Company, string CompanyName, PartnerDecisionKind Kind);
