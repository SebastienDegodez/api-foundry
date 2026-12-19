using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the operations Microcks serves for an Events API version
/// (EP-001-S24): the Anti-Corruption Layer that turns the service of
/// <c>GET /api/services/{name}:{version}?messages=true</c> (<c>404 Not Found</c> when Microcks does not hold it) into the
/// name of each of its operations (<c>SUBSCRIBE orders/created</c>), in Microcks' order. A service that is not an Events
/// one, and an operation without a name, give none.
/// </summary>
internal sealed class MicrocksRestEventOperations(MicrocksReads reads) : IMicrocksEventOperationsGateway
{
    private const string Events = "EVENT";

    public async ValueTask<IReadOnlyList<string>> EventOperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var held = await reads.GetOrNoneAsync(
            "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true", cancellationToken).ConfigureAwait(false);
        var service = held?.Path("service");
        return service is not null && service.Path("type").AsText(string.Empty) == Events
            ? [.. service.Path("operations").Elements().Select(operation => operation.Path("name").AsText(string.Empty)).Where(name => name.Length > 0)]
            : [];
    }
}
