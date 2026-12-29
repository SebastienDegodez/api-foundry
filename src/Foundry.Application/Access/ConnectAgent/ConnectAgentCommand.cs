using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Command: a person connects an agent of theirs that waits (A6.5), for one team space, to read or also to propose, and, only when they say so, to administer something
/// there for some days (A6.8).
/// </summary>
public sealed record ConnectAgentCommand(RoleDecisionId Id, AgentClient Client, TeamSpaceId Space, bool MayPropose)
{
    public AdministrationGiven? Administration { get; init; }
}

/// <summary>What a person gives an agent to administer, and for how many days.</summary>
public sealed record AdministrationGiven(AgentCharge Charge, int Days);
