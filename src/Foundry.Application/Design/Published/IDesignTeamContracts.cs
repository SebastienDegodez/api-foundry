using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (§11 Isolation): the contracts a team space may audit, from its repository and
/// from Microcks, and the sources that did not answer, as plain records; and one contract of the team's repository, read on
/// its main branch, as a plain record. Synchronous while the downstream port it serves is. Implemented by
/// <see cref="TeamContractsOfDesign"/>.
/// </summary>
public interface IDesignTeamContracts
{
    PublishedTeamContracts TeamContractsOf(TeamSpaceId teamSpaceId);

    /// <summary>The contract at that path of the team's declared repository, none when it is not read or does not answer.</summary>
    PublishedRepositoryContract? ContractAt(TeamSpaceId teamSpaceId, string artifact);

    /// <summary>The async twin of <see cref="TeamContractsOf"/>: the same contracts, read without blocking.</summary>
    ValueTask<PublishedTeamContracts> TeamContractsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="ContractAt"/>: the same contract, read without blocking.</summary>
    ValueTask<PublishedRepositoryContract?> ContractAtAsync(TeamSpaceId teamSpaceId, string artifact, CancellationToken cancellationToken);
}
