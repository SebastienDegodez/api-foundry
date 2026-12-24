using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Port: what a HAR import is checked on, the rights of the user who drops the file, and the hosts the contracts of a team space are served at, the scope of a HAR import (E2.17). Traffic observation
/// reads no contract: the composition root answers it through Test design's open host service. Refuses with
/// <see cref="ContractSourcesUnreachableException"/> when a source of the contracts did not answer.
/// </summary>
public interface IHarImportSources
{
    IUserAuthorization User();

    ValueTask<ServedHosts> ServedToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
