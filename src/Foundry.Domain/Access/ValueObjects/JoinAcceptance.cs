using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>What accepting a request decides (A2.10): a role in the team space it asked for, a decision like any other of the journal of the roles.</summary>
public sealed record JoinAcceptance(TeamSpaceId Space, RoleDecision Decision);
