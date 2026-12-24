namespace Foundry.Domain.Catalogue;

/// <summary>A recette address replaced by another one: none before the first declaration, none after a withdrawal.</summary>
public sealed record RecetteChange(RecetteAddress? From, RecetteAddress? To);
