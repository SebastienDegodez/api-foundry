namespace Foundry.Domain.ClientGeneration;

/// <summary>What changed, as the portal names it: its kind (<c>enum-value</c>) and its value (<c>PENDING</c>), empty when it has none.</summary>
public sealed record ChangedFact(string Kind, string Value);
