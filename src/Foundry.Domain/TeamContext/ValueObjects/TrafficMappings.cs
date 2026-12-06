using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The section <c>traffic</c> of a team's <c>.foundry/mappings.yaml</c> (PRD §10, §14), in file order. None without file
/// or section.
/// </summary>
public sealed record TrafficMappings(ValueList<TrafficMapping> Values)
{
    public static TrafficMappings None() => new([]);
}
