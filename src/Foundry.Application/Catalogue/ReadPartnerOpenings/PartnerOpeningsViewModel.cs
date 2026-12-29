using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Read model of the « Partenaires » tab of the page of an API (FR-601, Q1): each partner company the platform declares and
/// whether the API is open to it; whether the caller, who manages the partners for its owner team, may open or close it; and the journal of the
/// decisions about it, the most recent first.
/// </summary>
public sealed record PartnerOpeningsViewModel(ApiName Api, bool Changeable, IReadOnlyList<PartnerCompanyOpeningViewModel> Companies)
{
    /// <summary>The owner team the caller belongs to without « Partners: Manage »; none for who may decide, and for anyone outside the owner teams.</summary>
    public TeamSpaceId? MissingRightIn { get; init; }

    /// <summary>The decisions that opened or closed the API, the most recent first: « Inès · 2026-12-10 · Lumen Bank · ouverture ».</summary>
    public IReadOnlyList<PartnerDecisionViewModel> Decisions { get; init; } = [];

    /// <summary>What no partner sees of the API, in the order it was masked (FR-602).</summary>
    public IReadOnlyList<PartnerMaskInForceViewModel> Masks { get; init; } = [];

    /// <summary>The decisions that masked a part of the API or lifted a mask, the most recent first: « Inès · masque methods.delete · 2026-12-14 10:05 ».</summary>
    public IReadOnlyList<PartnerMaskDecisionViewModel> MaskDecisions { get; init; } = [];

    /// <summary>The operations who may decide can still mask, whole or in part; none for anyone else.</summary>
    public IReadOnlyList<MaskableOperationViewModel> Maskable { get; init; } = [];

    /// <summary>How many texts of the contract, descriptions, groups and names of examples, no partner reads because they name what is masked, or at least one company the API is open to because they name what it may not read (FR-607): told to who may decide alone, never which company.</summary>
    public int Withheld { get; init; }

    /// <summary>
    /// How many published breaking changes at least one company the API is open to does not read, or whose guide it does not read
    /// whole (FR-609): told to who may decide alone, never which company nor why.
    /// </summary>
    public int GuidesWithheld { get; init; }
}

/// <summary>A mask in force, and what it does on the contract in force.</summary>
public sealed record PartnerMaskInForceViewModel(PartnerMaskViewModel Mask, PartnerMaskStanding Standing);

/// <summary>An operation partners see: its verb and path, and its name.</summary>
public sealed record MaskableOperationViewModel(string Operation, string Name);

/// <summary>A partner company, its name, whether the API is open to it, and whether the opening an import proposed awaits the owner team (« à confirmer »).</summary>
public sealed record PartnerCompanyOpeningViewModel(string Company, string Name, bool Open, bool Awaiting);

/// <summary>
/// One decision of the journal: who made it, when, for which company (its name, the last one it had when it was withdrawn
/// since) and whether it opened or closed the API, or dismissed what an import proposed.
/// </summary>
public sealed record PartnerDecisionViewModel(string By, DateTimeOffset At, string Company, string CompanyName, PartnerDecisionKind Kind);
