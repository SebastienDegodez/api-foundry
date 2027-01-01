using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Port: the APIs a team space owns now, and the file its repository holds the contract of one in.</summary>
public interface IContractsOfTeamSpace : IApisOfTeamSpace
{
    /// <summary>
    /// The file of the contract of this API in the repository the team space declares, on its main branch: the one of this version when the
    /// repository holds several; none when it holds none. Refused with <see cref="ForgeUnavailableException"/> when the forge does not answer, with
    /// <see cref="EvolutionOutdatedException"/> when the file is no longer one whose comments Foundry tells from its text.
    /// </summary>
    Task<EvolvedContractFile?> FileOfAsync(TeamSpaceId space, ApiIdentity api, CancellationToken cancellationToken);
}
