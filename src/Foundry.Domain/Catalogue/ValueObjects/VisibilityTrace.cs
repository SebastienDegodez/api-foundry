namespace Foundry.Domain.Catalogue;

/// <summary>Who decided the visibility of an API and when.</summary>
public sealed record VisibilityTrace(VisibilityDecider By, DateTimeOffset At);
