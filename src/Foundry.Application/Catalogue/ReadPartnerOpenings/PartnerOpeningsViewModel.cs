using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the « Partenaires » tab of the page of an API (FR-601, Q1): each partner company the platform declares and
/// whether the API is open to it; whether the caller, of its owner team, may open or close it; and the journal of the
/// decisions about it, the most recent first.
/// </summary>
public sealed record PartnerOpeningsViewModel(ApiName Api, bool Changeable, IReadOnlyList<PartnerCompanyOpeningViewModel> Companies)
{
    /// <summary>The decisions that opened or closed the API, the most recent first: « Inès · 2026-12-10 · Lumen Bank · ouverture ».</summary>
    public IReadOnlyList<PartnerDecisionViewModel> Decisions { get; init; } = [];
}

/// <summary>A partner company, its name, and whether the API is open to it.</summary>
public sealed record PartnerCompanyOpeningViewModel(string Company, string Name, bool Open);

/// <summary>
/// One decision of the journal: who made it, when, for which company (its name, its slug when the platform no longer
/// declares it) and whether it opened or closed the API.
/// </summary>
public sealed record PartnerDecisionViewModel(string By, DateTimeOffset At, string Company, string CompanyName, PartnerDecisionKind Kind);
