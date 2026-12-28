using Foundry.Api.Security;
using Foundry.Application.Access;

namespace Foundry.Api.Access;

/// <summary>
/// <c>GET /api/admin/identity-provider</c> (PRD-access A1.7): the identity provider, and the identifier, the name, the e-mail and the groups it sent
/// of the administrator of the instance who asks, at their sign-in or at the last renewal of their session. Nothing changes it, and no cache
/// keeps it.
/// </summary>
internal static class IdentityProviderEndpoints
{
    public static RouteGroupBuilder MapIdentityProvider(this RouteGroupBuilder api)
    {
        api.MapAdministration().MapGet("/identity-provider", (HttpContext context, ReadIdentityProviderUseCase read) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return read.Handle();
        });
        return api;
    }
}
