namespace Foundry.Domain.Catalogue;

/// <summary>Who decided the recette address of an API and when.</summary>
public sealed record RecetteTrace(RecetteDecider By, DateTimeOffset At);
