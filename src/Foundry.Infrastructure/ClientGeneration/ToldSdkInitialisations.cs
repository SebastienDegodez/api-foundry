using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The initialisations on the forge (EP-007), the « SDK » tab told of each: whoever initialises a repository reads its state on
/// the forge, never one kept, and the tab then reads it there again, with the pull request opened now, or by another click.
/// </summary>
internal sealed class ToldSdkInitialisations(ISdkInitialisationsGateway forge, KeptSdkRepositoryStates tab) : ISdkInitialisationsGateway
{
    public Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken)
    {
        tab.Forget(repository);
        return forge.StateOfAsync(repository, cancellationToken);
    }

    public Uri AddressOf(RepositoryName repository) => forge.AddressOf(repository);

    public async Task OpenAsync(SdkInitialisationId id, SdkInitialisation initialisation, TeamSpaceId owner, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(initialisation);
        try
        {
            await forge.OpenAsync(id, initialisation, owner, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            tab.Forget(initialisation.Repository);
        }
    }
}
