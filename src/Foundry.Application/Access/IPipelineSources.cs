using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Port, read only: what the use cases of the trusted pipelines (EP-007) ask of the catalogue, of the repositories of the team spaces, of the SDK
/// repositories and of the forge. Read again on every call.
/// </summary>
public interface IPipelineSources
{
    /// <summary>The names of the APIs this team space owns now, those private to it included.</summary>
    Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken);

    /// <summary>The names of the private APIs a person of these teams is never told of.</summary>
    Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);

    /// <summary>The team spaces each of these repositories is bound to now, told at one same moment.</summary>
    Task<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken);

    /// <summary>The SDK repositories given to Foundry whose pipeline reads the contract of its API.</summary>
    Task<IReadOnlyList<SdkPipeline>> SdksAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The repository that has this name on its forge now, or had it before it was renamed, with the one it has, read as Foundry's application; none when it cannot read it. A forge that does not answer
    /// is <see cref="PipelineForgeUnavailableException"/>.
    /// </summary>
    Task<ForgeRepository?> FindAsync(RepositoryName repository, CancellationToken cancellationToken);
}
