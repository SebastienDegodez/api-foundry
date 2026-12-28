using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the operations Microcks serves for an Events API version
/// (EP-001-S24): the Anti-Corruption Layer that turns the service of
/// <c>GET /api/services/{name}:{version}?messages=true</c> (<c>404 Not Found</c> when Microcks does not hold it) into the
/// name of each of its operations (<c>SUBSCRIBE orders/created</c>), in Microcks' order. A service that is not an Events
/// one, and an operation without a name, give none. Its contract is its <c>ASYNC_API_SPEC</c> resource, the main artifact
/// first (<c>GET /api/resources/service/{id}</c>).
/// </summary>
internal sealed class MicrocksRestEventOperations(MicrocksReads reads) : IMicrocksEventOperationsGateway, IMicrocksEventContractsGateway
{
    private const string Events = "EVENT";
    private const string AsyncApi = "ASYNC_API_SPEC";

    public async ValueTask<IReadOnlyList<string>> EventOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await ServiceAsync(api, cancellationToken).ConfigureAwait(false) is { } service
            ? [.. service.Path("operations").Elements().Select(operation => operation.Path("name").AsText(string.Empty)).Where(name => name.Length > 0)]
            : [];

    public async ValueTask<ContractDocument?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await ServiceAsync(api, cancellationToken).ConfigureAwait(false) is { } service
        && (await reads.GetAsync("/api/resources/service/" + Uri.EscapeDataString(service.Path("id").AsText()), cancellationToken).ConfigureAwait(false)).Elements()
            .Where(resource => resource.Path("type").AsText() == AsyncApi)
            .MaxBy(resource => resource.Path("mainArtifact").AsBoolean(false)) is { } contract
            ? new ContractDocument(contract.Path("name").AsText(), contract.Path("content").AsText())
            : null;

    /// <summary>The service of the API; none when Microcks holds no such Events API.</summary>
    private async Task<JsonTree?> ServiceAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var held = await reads.GetOrNoneAsync(
            "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true", cancellationToken).ConfigureAwait(false);
        return held?.Path("service") is { } service && service.Path("type").AsText(string.Empty) == Events ? service : null;
    }
}
