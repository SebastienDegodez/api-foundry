using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port (EP-007): what the forge knows the SDK repository given for an API and a language by, read now by its name, whatever repository holds it; none when no repository
/// is given for them, or when Foundry's application no longer reads it. One whose pipeline was revoked is <see cref="SdkPipelineRevokedException"/>, whoever asks.
/// </summary>
public interface ISdkRepositoryIdentitiesGateway
{
    Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken);
}
