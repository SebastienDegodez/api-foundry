namespace Foundry.Application.Access;

/// <summary>The team spaces known to Foundry, by name.</summary>
public sealed record TeamSpacesViewModel(IReadOnlyList<string> Spaces);
