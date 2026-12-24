using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port (EP-007): the contracts of the APIs in the git repositories of their owner teams, read by Foundry with its own rights,
/// never a repository no administrator bound. A forge that does not answer is <see cref="SdkRepositoryForgeUnavailableException"/>.
/// </summary>
public interface ISdkContractOriginsGateway
{
    /// <summary>
    /// The file Microcks imports this API from, at the last commit whose text declares this version; none when Microcks imports it
    /// from no file of a bound repository, or no recent commit declares it.
    /// </summary>
    Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>The bytes of that file at that commit, as git holds them; none when the repository no longer holds them.</summary>
    Task<SdkContractFile?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken);
}
