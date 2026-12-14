using Foundry.Application.Shared.Design;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: what the audit of a team space's contracts reads, on top of the owned audits it already answers
/// (<see cref="IOwnedAuditSources"/>): the contracts the team space may audit, the outline of one contract's text and the
/// audit rule choices the team wrote. Read-only: the adapter only forwards each read, and the use case applies the rules.
/// </summary>
public interface IAuditContractsSources : IOwnedAuditSources
{
    /// <summary>The contracts a team space may audit.</summary>
    ValueTask<AuditableContracts> ContractsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The audit rule choices a team space wrote; none when it wrote none.</summary>
    ValueTask<TeamAuditChoices> RuleChoicesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>A contract's text read into what the audit rules read of it; refused when the audit cannot walk it.</summary>
    ContractOutline Outline(string content);
}
