using Foundry.Application.ClientGeneration.Published;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// The implementation of <see cref="IGivenSdkRepositories"/>: the repositories whose own CI regenerates them (<c>SdkRepository.RegeneratesItself</c>), the
/// only ones whose token Foundry accepts. No entry point: the downstream adapters call it through the interface.
/// </summary>
public sealed class GivenSdkRepositories(ISdkRepositoriesGateway repositories) : IGivenSdkRepositories
{
    public async Task<IReadOnlyList<GivenSdkRepository>> ReadAsync(CancellationToken cancellationToken) =>
        [.. (await repositories.ReadAsync(cancellationToken)).All.Where(repository => repository.RegeneratesItself)
            .Select(repository => new GivenSdkRepository(repository.Target.Api, repository.Repository, repository.Gift?.Person, repository.Gift?.At))];
}
