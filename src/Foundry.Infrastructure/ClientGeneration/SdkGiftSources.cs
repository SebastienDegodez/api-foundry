using Foundry.Application.ClientGeneration;
using Foundry.Application.Shared;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>The port <see cref="ISdkGiftSources"/> of the gift of an SDK repository (EP-007), forwarding: the languages the instance offers, the APIs of the catalogue and the pipelines revoked. Decides nothing.</summary>
internal sealed class SdkGiftSources(OfferedLanguages offered, ISdkPipelineRevocations revocations, IApiProvenances apis) : ISdkGiftSources
{
    public OfferedLanguages Offered() => offered;

    public async Task<bool> HasContractAsync(ApiName api, CancellationToken cancellationToken) =>
        (await apis.ReadAsync(cancellationToken).ConfigureAwait(false)).Apis.Any(known => known.Api.Name == api);

    public Task<bool> IsRevokedAsync(SdkRepository given, CancellationToken cancellationToken) => revocations.IsRevokedAsync(given, cancellationToken);
}
