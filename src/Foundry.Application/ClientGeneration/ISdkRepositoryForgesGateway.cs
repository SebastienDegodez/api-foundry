using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port of <see cref="GiveSdkRepositoryUseCase"/> (EP-007): what the forge of a repository answers of it, as Foundry's
/// application, never with a person's token; it reads, never creates a repository. A forge that cannot be reached is
/// <see cref="SdkRepositoryForgeUnavailableException"/>; a forge Foundry does not serve SDK repositories on yet,
/// <see cref="SdkRepositoryForgeNotServedException"/>.
/// </summary>
public interface ISdkRepositoryForgesGateway
{
    /// <summary>
    /// The name of the repository on its forge: Azure DevOps answers to a name in another case and to an id, and tells the name;
    /// GitHub has only the one written. None when Azure DevOps shows Foundry's identity no such repository.
    /// </summary>
    Task<RepositoryName?> NameOfAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>The rights the application holds on the repository; none when it is not installed there (its identity does not see it, on Azure DevOps), or the repository does not exist.</summary>
    Task<ForgeRights?> RightsOnAsync(RepositoryName repository, CancellationToken cancellationToken);

    /// <summary>What the default branch of the repository holds at its root; empty for a repository without a commit.</summary>
    Task<RepositoryRoot> RootOfAsync(RepositoryName repository, CancellationToken cancellationToken);
}
