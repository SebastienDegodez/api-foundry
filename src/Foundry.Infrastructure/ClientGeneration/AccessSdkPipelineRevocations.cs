using Foundry.Application.Access.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The port <see cref="ISdkPipelineRevocations"/> of the SDK repositories (EP-007) answered by the published query of the trusted pipelines, <see cref="IRevokedSdkPipelines"/>, whose journal nobody can read is <see cref="SdkPipelineRevocationsUnreadableException"/>.</summary>
internal sealed class AccessSdkPipelineRevocations(IRevokedSdkPipelines revoked) : ISdkPipelineRevocations
{
    public async Task<bool> IsRevokedAsync(SdkRepository given, CancellationToken cancellationToken)
    {
        try
        {
            return await revoked.IsRevokedAsync(given.Target.Api, given.Repository, given.Gift?.At, cancellationToken).ConfigureAwait(false);
        }
        catch (TrustedPipelinesUnreadableException unreadable)
        {
            throw new SdkPipelineRevocationsUnreadableException(unreadable);
        }
    }
}
