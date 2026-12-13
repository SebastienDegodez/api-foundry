using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (§11 Isolation): the contracts a team space may audit, from its repository and
/// from Microcks, and the sources that did not answer, as plain records. Synchronous while the downstream port it serves
/// is. Implemented by <see cref="TeamContractsOfDesign"/>.
/// </summary>
public interface IDesignTeamContracts
{
    PublishedTeamContracts TeamContractsOf(TeamSpaceId teamSpaceId);
}
