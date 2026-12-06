namespace Foundry.Domain.Design;

/// <summary>A scenario's stable reference, and its name as the feature file writes it (E1.3).</summary>
public sealed record ScenarioTitle(ScenarioReference Reference, string Name);
