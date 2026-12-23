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

    /// <summary>What no partner sees of the API, in the order it was masked (FR-602).</summary>
    public IReadOnlyList<PartnerMaskInForceViewModel> Masks { get; init; } = [];

    /// <summary>The decisions that masked a part of the API or lifted a mask, the most recent first: « Inès · masque methods.delete · 2026-12-14 10:05 ».</summary>
    public IReadOnlyList<PartnerMaskDecisionViewModel> MaskDecisions { get; init; } = [];

    /// <summary>What the owner team may still mask, by operation; none for anyone else.</summary>
    public IReadOnlyList<MaskableOperationViewModel> Maskable { get; init; } = [];
}

/// <summary>A mask in force, and what it does on the contract in force.</summary>
public sealed record PartnerMaskInForceViewModel(PartnerMaskViewModel Mask, PartnerMaskStanding Standing);

/// <summary>
/// An operation partners see: its verb and path, its name, those of its fields and of its examples not masked yet; a field a
/// request requires is named, but cannot be masked.
/// </summary>
public sealed record MaskableOperationViewModel(string Operation, string Name, IReadOnlyList<MaskableFieldViewModel> Fields, IReadOnlyList<string> Examples);

/// <summary>A field the owner team may mask, unless a request requires it.</summary>
public sealed record MaskableFieldViewModel(PartnerMaskedFieldViewModel Field, bool Required);

/// <summary>A partner company, its name, and whether the API is open to it.</summary>
public sealed record PartnerCompanyOpeningViewModel(string Company, string Name, bool Open);

/// <summary>
/// One decision of the journal: who made it, when, for which company (its name, its slug when the platform no longer
/// declares it) and whether it opened or closed the API.
/// </summary>
public sealed record PartnerDecisionViewModel(string By, DateTimeOffset At, string Company, string CompanyName, PartnerDecisionKind Kind);
