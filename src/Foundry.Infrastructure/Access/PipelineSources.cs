using Foundry.Application.Access;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Forges;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// Forwards what the use cases of the trusted pipelines (EP-007) read to who holds it: the APIs of the team spaces to the catalogue
/// (<see cref="ITeamSpaceApis"/>), the bindings of the repositories to Team context (<see cref="ITeamSpaceRepositoryOwners"/>), the SDK repositories to
/// the client generation (<see cref="IGivenSdkRepositories"/>), and a repository to its forge. It decides nothing.
/// </summary>
internal sealed class PipelineSources(ITeamSpaceApis apis, ITeamSpaceRepositoryOwners owners, IGivenSdkRepositories sdks, IPipelineRepositories forge) : IPipelineSources
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => apis.OwnedByAsync(space, [space], cancellationToken);

    public Task<IReadOnlySet<ApiName>> HiddenFromAsync(IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => apis.HiddenFromAsync(teams, cancellationToken);

    public async Task<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
        await owners.OwnersOfAsync(repositories, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<SdkPipeline>> SdksAsync(CancellationToken cancellationToken) =>
    [
        .. (await sdks.ReadAsync(cancellationToken).ConfigureAwait(false)).Select(given => new SdkPipeline(
            new PipelineAccess(given.Api, given.Repository), given is { Person: { } person, At: { } at } ? new RoleTrace(person, at) : null)),
    ];

    public Task<ForgeRepository?> FindAsync(RepositoryName repository, CancellationToken cancellationToken) => forge.FindAsync(repository, cancellationToken);
}
