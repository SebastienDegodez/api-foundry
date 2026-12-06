namespace Foundry.Domain.Design;

/// <summary>The scenario an example comes from and how it was linked: the traceability requirement → example (E1.3).</summary>
public sealed record ScenarioTrace(ScenarioReference Reference, LinkOrigin Link);
