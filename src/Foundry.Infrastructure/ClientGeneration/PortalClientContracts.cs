using Foundry.Application.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Adapter of <see cref="IClientContractsGateway"/>: asks the Foundry instance, with the person's identity, for the
/// contract its catalogue serves to them (<c>GET /api/portal/apis/{name}/client-contract</c>, EP-004-S02 Q6); a refusal of
/// the instance passes as it is (<see cref="FoundryRefusedException"/>), in the person's language.
/// </summary>
internal sealed class PortalClientContracts(FoundryInstance foundry) : IClientContractsGateway
{
    public async Task<ServedClientContract> ServedAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        var served = await foundry.ClientContractAsync(api.Value, cancellationToken);
        return new ServedClientContract(
            new ApiIdentity(new ApiName(served.Path("name").AsText()), new ApiVersion(served.Path("version").AsText())),
            served.Path("content").AsText());
    }
}
