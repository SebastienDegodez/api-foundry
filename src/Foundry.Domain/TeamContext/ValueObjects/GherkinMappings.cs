using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.TeamContext;

/// <summary>
/// The section <c>gherkin</c> of a team's <c>.foundry/mappings.yaml</c> (PRD §10, §14): its scenario references and its
/// step patterns, each linked to an operation, in file order. None without file or section.
/// </summary>
public sealed record GherkinMappings(ValueList<GherkinMapping> Scenarios, ValueList<GherkinMapping> Steps)
{
    public static GherkinMappings None() => new([], []);
}
