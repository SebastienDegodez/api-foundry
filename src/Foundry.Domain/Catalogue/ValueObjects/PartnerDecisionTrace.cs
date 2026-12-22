namespace Foundry.Domain.Catalogue;

/// <summary>Who decided about a partner company, and when (FR-601, FR-603): « Inès · 2026-12-10 ».</summary>
public sealed record PartnerDecisionTrace(PartnerDecider By, DateTimeOffset At);
