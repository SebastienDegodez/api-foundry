using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port (EP-007): reads the contracts Foundry imported for the SDK repositories. The queries hold it alone.</summary>
public interface ISdkContractImportsGateway
{
    Task<SdkContractImports> ReadAsync(CancellationToken cancellationToken);
}
