namespace Foundry.Application.Shared.TeamContext;

/// <summary>Published record: a value discarded for good for a field, as text (E4.2, E4.7).</summary>
public sealed record DiscardedValue(string Field, string Value);
