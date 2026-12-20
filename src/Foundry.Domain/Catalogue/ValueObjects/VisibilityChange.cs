namespace Foundry.Domain.Catalogue;

/// <summary>A visibility of an API replaced by another one: « visibilité : interne → publique ».</summary>
public sealed record VisibilityChange(ApiVisibility From, ApiVisibility To);
