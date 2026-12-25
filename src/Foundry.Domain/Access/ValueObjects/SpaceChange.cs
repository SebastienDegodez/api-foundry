namespace Foundry.Domain.Access;

/// <summary>What a decision does: it creates the space or renames it, and the name the space has from then on.</summary>
public sealed record SpaceChange(SpaceStep Step, NamedSpace Named);
