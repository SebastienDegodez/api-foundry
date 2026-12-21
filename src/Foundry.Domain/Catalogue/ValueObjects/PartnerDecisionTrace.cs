namespace Foundry.Domain.Catalogue;

/// <summary>Who opened or closed an API to a partner company, and when (FR-601, Q1): « Inès · 2026-12-10 ».</summary>
public sealed record PartnerDecisionTrace(PartnerDecider By, DateTimeOffset At);
