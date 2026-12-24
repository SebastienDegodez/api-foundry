using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port (EP-007): starts the CI of an SDK repository, as Foundry's application, so that it regenerates its code from this
/// contract; it is told the repository and the commit of the contract, never a token.
/// </summary>
public interface ISdkRegenerationsGateway
{
    Task RequestAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken);
}
