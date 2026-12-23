using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: the roles of a team space and the journal of the decisions that gave them (A2.2, principle 7).</summary>
public sealed record ListSpaceRolesQuery(TeamSpaceId Space);
