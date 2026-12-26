using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port: whether the pipeline of an SDK repository was revoked for its API (EP-007), read again on every call; it fails with <see cref="SdkPipelineRevocationsUnreadableException"/> while nobody can tell.</summary>
public interface ISdkPipelineRevocations
{
    Task<bool> IsRevokedAsync(SdkRepository given, CancellationToken cancellationToken);
}
