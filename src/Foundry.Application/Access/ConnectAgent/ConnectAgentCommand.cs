using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Command: a person connects an agent of theirs that waits (A6.5), for one team space, to read or also to propose.</summary>
public sealed record ConnectAgentCommand(RoleDecisionId Id, AgentClient Client, TeamSpaceId Space, bool MayPropose);
