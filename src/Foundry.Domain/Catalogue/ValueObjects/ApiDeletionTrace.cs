namespace Foundry.Domain.Catalogue;

/// <summary>Who deleted an API or restored it, and when.</summary>
public sealed record ApiDeletionTrace(string Person, DateTimeOffset At);
