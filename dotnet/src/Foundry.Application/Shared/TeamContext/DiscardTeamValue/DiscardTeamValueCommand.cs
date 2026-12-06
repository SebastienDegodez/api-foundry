using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Command of the open host service: discard for good this value of this field in the team space, by its author (E4.2, E4.7).</summary>
public sealed record DiscardTeamValueCommand(TeamSpaceId TeamSpaceId, string Field, string Value, string Author);
