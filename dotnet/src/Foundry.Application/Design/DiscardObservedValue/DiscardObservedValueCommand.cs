using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Command: a person discards for good a value the team space's traffic proposes to one of its dictionaries (E4.7).</summary>
public sealed record DiscardObservedValueCommand(TeamSpaceId TeamSpaceId, string? Field, string? Value, string Author);
