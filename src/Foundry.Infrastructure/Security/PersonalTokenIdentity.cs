using System.Security.Claims;
using Foundry.Domain.Access;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The identity Foundry builds for a call made with a personal token (A6.1): the person as they were last read, and the limits of the
/// token. It is told by its authentication type, which only Foundry gives: whatever a token of the provider claims, it is never read as
/// limits, and the limits of a personal token are never lost.
/// </summary>
internal static class PersonalTokenIdentity
{
    /// <summary>The authentication type of these identities, and the scheme that checks the tokens.</summary>
    internal const string Type = "FoundryPersonalToken";

    internal static ClaimsPrincipal Of(TokenBearer bearer, string nameClaim)
    {
        var (((issuer, subject), (login, holders)), scope) = bearer;
        List<Claim> claims =
        [
            new(ClaimsUserAuthorization.IssuerClaim, issuer), new("sub", subject), new(nameClaim, login), .. ScopeClaims.Of(scope),
            .. holders.OfType<GroupName>().Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group.Value)),
            .. holders.OfType<PersonEmail>().SelectMany(address => new[]
            {
                new Claim(ClaimsUserAuthorization.EmailClaim, address.Value), new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            }),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Type, nameClaim, ClaimsUserAuthorization.GroupsClaim));
    }
}
