using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Published command: discard for good this value of this field in the team space (E4.2, E4.7), by its author.</summary>
public sealed record DiscardTeamValueCommand(TeamSpaceId TeamSpaceId, string Field, string Value, string Author);
