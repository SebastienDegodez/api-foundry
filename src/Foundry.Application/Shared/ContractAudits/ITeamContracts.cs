using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the contracts a team space may audit, from its repository and from Microcks (§11 Isolation), and one contract of
/// its repository read on its main branch. Contract audits read no source themselves: the composition root answers them
/// through Test design's published queries <c>IDesignTeamContracts</c> (<c>TeamContractsOf</c>, <c>ContractAt</c>), whose
/// answers the adapter translates into <see cref="AuditableContracts"/> and <see cref="RepositoryContract"/>.
/// </summary>
public interface ITeamContracts
{


    /// <summary>The contracts a team space may audit.</summary>
    ValueTask<AuditableContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The contract at that path of the team's declared repository, on the main branch; none when it is not read or does not answer.</summary>
    ValueTask<RepositoryContract?> AtAsync(TeamSpaceId teamSpaceId, string artifact, CancellationToken cancellationToken);
}
