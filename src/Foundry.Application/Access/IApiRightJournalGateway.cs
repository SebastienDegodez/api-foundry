using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Port: the journal of the rights given on single APIs (A2.2, principle 7), read to know those in force, and appended,
/// never rewritten; a decision of an identifier already recorded is never kept twice.
/// </summary>
public interface IApiRightJournalGateway
{
    /// <summary>The rights the decisions of this team space give, in the order they were recorded.</summary>
    Task<ApiRights> ReadAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>Records this decision on an API of this team space under its identifier.</summary>
    Task RecordAsync(TeamSpaceId space, RoleDecisionId id, ApiRightDecision decision, CancellationToken cancellationToken);
}
