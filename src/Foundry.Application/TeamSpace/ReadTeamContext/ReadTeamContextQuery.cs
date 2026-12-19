using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Query: the team context an agent reads (FR-203, FR-205): the team space the person consented the agent for, none when
/// the token names none; the team spaces the person belongs to now; and the team the agent asks for, none for the
/// consented one. The entry point reads the first two from the identity, never the use case.
/// </summary>
public sealed record ReadTeamContextQuery(TeamSpaceId? Consented, IReadOnlyList<TeamSpaceId> MemberOf, string? Asked);
