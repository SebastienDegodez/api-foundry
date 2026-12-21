using Foundry.Application.Shared;

namespace Foundry.Application.ClientGeneration;

/// <summary>Handles <see cref="InitialiseSdkRepositoryCommand"/> (EP-007).</summary>
public sealed class InitialiseSdkRepositoryUseCase(
    IUserAuthorization authorization,
    ISdkRepositoriesGateway repositories,
    ISdkInitialisationSources sources,
    ISdkProjectsGateway projects,
    ISdkInitialisationsGateway initialisations)
{
    public Task HandleAsync(InitialiseSdkRepositoryCommand command, CancellationToken cancellationToken) =>
        throw new NotImplementedException((authorization, repositories, sources, projects, initialisations).ToString());
}
