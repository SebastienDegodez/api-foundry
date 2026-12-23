using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.FoundryInstances;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Adapter of <see cref="IDeclaredRecettesGateway"/> (FR-502): asks the Foundry instance, with the identity of the person, for
/// the recette address of the API (<c>GET /api/portal/apis/{name}/recette</c>). What it serves is checked again
/// (<see cref="RecetteAddress.Served"/>): the secret goes to no address of another kind, whatever the instance says. A refusal
/// passes as it is (<see cref="FoundryRefusedException"/>).
/// </summary>
internal sealed class PortalDeclaredRecettes(FoundryInstance foundry) : IDeclaredRecettesGateway
{
    public async Task<RecetteAddress?> AddressOfAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        return RecetteAddress.Served((await foundry.ApiRecetteAsync(api.Value, cancellationToken)).Path("address").AsText(string.Empty));
    }
}
