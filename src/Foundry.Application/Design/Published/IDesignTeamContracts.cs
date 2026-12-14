using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (§11 Isolation): the contracts a team space may audit, from its repository and
/// from Microcks, and the sources that did not answer, as plain records; and one contract of the team's repository, read on
/// its main branch, as a plain record. Implemented by <see cref="TeamContractsOfDesign"/>.
/// </summary>
public interface IDesignTeamContracts
{
    /// <summary>The contracts a team space may audit.</summary>
    ValueTask<PublishedTeamContracts> TeamContractsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The contract at that path of the team's declared repository, none when it is not read or does not answer.</summary>
    ValueTask<PublishedRepositoryContract?> ContractAtAsync(TeamSpaceId teamSpaceId, string artifact, CancellationToken cancellationToken);
}
