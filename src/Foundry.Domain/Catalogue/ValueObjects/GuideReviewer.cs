using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The owner team that reviewed a migration guide, and when (FR-304): « relu par payments-team le 2026-12-10 ».</summary>
public sealed record GuideReviewer(TeamSpaceId Team, DateTimeOffset At);
