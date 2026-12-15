using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Command: one pass that sums the counts of every replica, run by the projector after the catalogue (FR-102, FR-103).</summary>
public sealed record SumTrafficCountsCommand(PassId PassId);
