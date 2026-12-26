using Foundry.Application.Access.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The port <see cref="ISdkPipelineRevocations"/> of the SDK repositories (EP-007) answered by the published query of the trusted pipelines, <see cref="IRevokedSdkPipelines"/>.</summary>
internal sealed class AccessSdkPipelineRevocations(IRevokedSdkPipelines revoked) : ISdkPipelineRevocations
{
    public Task<bool> IsRevokedAsync(SdkRepository given, CancellationToken cancellationToken) =>
        revoked.IsRevokedAsync(given.Target.Api, given.Repository, given.Gift?.At, cancellationToken);
}
