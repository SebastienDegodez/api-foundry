using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port (EP-007): the SDK repository the command line runs in: its manifest, <c>.foundry/manifest.json</c>, and the Kiota its
/// <c>.config/dotnet-tools.json</c> pins; refused with <see cref="SdkManifestUnreadableException"/> when either is missing or
/// cannot be read.
/// </summary>
public interface ISdkCheckoutGateway
{
    Task<SdkCheckout> ReadAsync(CancellationToken cancellationToken);
}
