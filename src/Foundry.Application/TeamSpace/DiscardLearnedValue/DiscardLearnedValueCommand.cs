using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: a person discards for good a value the team space's memory proposes for promotion (E4.2).</summary>
public sealed record DiscardLearnedValueCommand(TeamSpaceId TeamSpaceId, string Field, string Value, string Author);
