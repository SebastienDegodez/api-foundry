using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The port <see cref="ISdkGiftSources"/> of the gift of an SDK repository (EP-007), forwarding: the languages the instance offers and the pipelines revoked. Decides nothing.</summary>
internal sealed class SdkGiftSources(OfferedLanguages offered, ISdkPipelineRevocations revocations) : ISdkGiftSources
{
    public OfferedLanguages Offered() => offered;

    public Task<bool> IsRevokedAsync(SdkRepository given, CancellationToken cancellationToken) => revocations.IsRevokedAsync(given, cancellationToken);
}
