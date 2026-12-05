using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamContext;

/// <summary>Command: record the choices of the caller's team space's first launch, run by this person (E5.6).</summary>
public sealed record SetUpTeamSpaceCommand(TeamSpaceId TeamSpaceId, SetupAuthor Author, TeamSetup Setup);
