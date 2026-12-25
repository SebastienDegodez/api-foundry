using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The port <see cref="ISdkContractsInForce"/> (EP-007), forwarding to the catalogue's published <see cref="IContractsInForce"/>;
/// an instance without the address of its Microcks is <see cref="SdkContractUnreadableException"/>. Decides nothing.
/// </summary>
internal sealed class CatalogueSdkContractsInForce(IContractsInForce contracts) : ISdkContractsInForce
{
    public Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken) => contracts.VersionOfAsync(api, cancellationToken);

    public async Task<IReadOnlyList<SdkGuidedChangeViewModel>> GuidedChangesOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        [.. (await contracts.GuidedChangesOfAsync(api, cancellationToken).ConfigureAwait(false))
            .Select(guided => new SdkGuidedChangeViewModel(guided.Operation, guided.Part, guided.Location, guided.Kind, guided.Value, guided.Sign))];

    public string MockOf(ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(api);
        return contracts.MockOf(api) ?? throw new SdkContractUnreadableException(api.Name);
    }
}
