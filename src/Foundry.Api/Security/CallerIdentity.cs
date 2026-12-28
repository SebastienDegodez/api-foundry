using Foundry.Domain.Access;
using Foundry.Infrastructure.Security;

namespace Foundry.Api.Security;

/// <summary>The caller as their provider names them, the same whatever their name becomes; one without identifier, by their name.</summary>
internal static class CallerIdentity
{
    public static PersonId Of(HttpContext context) => new(
        (context.User.FindFirst("iss") ?? context.User.FindFirst(UserAuthorizationModule.ProviderClaim))?.Value ?? string.Empty,
        context.User.FindFirst("sub")?.Value ?? CallerName.Of(context).Name);
}
