using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: where an SDK repository stands, as its forge tells it to Foundry's application (EP-007): autonomous when its default
/// branch holds the manifest, initialising while the pull request of its initialisation is open, to initialise otherwise. The
/// query holds it alone; the command that initialises holds <see cref="ISdkInitialisationsGateway"/>.
/// </summary>
public interface ISdkRepositoryStatesGateway
{
    Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken);
}
