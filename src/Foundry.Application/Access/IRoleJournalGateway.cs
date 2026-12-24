using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the roles of the team spaces (A2.2, principle 7), read to know the roles in force, and appended,
/// never rewritten; a decision of an identifier already recorded is never kept twice.
/// </summary>
public interface IRoleJournalGateway
{
    /// <summary>The roles the decisions of this team space give, in the order they were recorded.</summary>
    Task<SpaceRoles> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>Records this decision on a role of this team space under its identifier.</summary>
    Task RecordAsync(TeamSpaceId space, RoleDecisionId id, RoleDecision decision, CancellationToken cancellationToken);
}
