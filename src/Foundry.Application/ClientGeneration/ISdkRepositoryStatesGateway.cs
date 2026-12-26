using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: where an SDK repository stands, as its forge tells it to Foundry's application (EP-007): autonomous when its default
/// branch holds the manifest, with the regeneration a pull request open proposes, initialising while the pull request of its initialisation is open, to initialise otherwise,
/// unknown while its forge tells nothing of it (it does not answer, or Foundry's application cannot read it); and the address
/// of the repository on its forge, which needs no answer of the forge. The query holds it alone; the command that initialises
/// holds <see cref="ISdkInitialisationsGateway"/>.
/// </summary>
public interface ISdkRepositoryStatesGateway
{
    Task<SdkRepositoryState> StateOfAsync(SdkRepository repository, CancellationToken cancellationToken);

    /// <summary>The page of the repository on its forge: <c>https://github.com/payments-team/acme-payments-sdk-dotnet</c>.</summary>
    Uri AddressOf(RepositoryName repository);
}
