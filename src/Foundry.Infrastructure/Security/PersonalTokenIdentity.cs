using System.Globalization;
using System.Security.Claims;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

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

    private const string SpaceClaim = "foundry_token_space";
    private const string PermissionClaim = "foundry_token_permission";

    internal static ClaimsPrincipal Of(TokenBearer bearer, string nameClaim)
    {
        var (((issuer, subject), (login, holders)), (space, permission)) = bearer;
        List<Claim> claims =
        [
            new("sub", subject), new(nameClaim, login), new(SpaceClaim, space.Value), new(PermissionClaim, ((int)permission).ToString(CultureInfo.InvariantCulture)),
            .. issuer is null ? [] : new[] { new Claim(ClaimsUserAuthorization.IssuerClaim, issuer) },
            .. holders.OfType<GroupName>().Select(group => new Claim(ClaimsUserAuthorization.GroupsClaim, group.Value)),
            .. holders.OfType<PersonEmail>().SelectMany(address => new[]
            {
                new Claim(ClaimsUserAuthorization.EmailClaim, address.Value), new Claim(ClaimsUserAuthorization.EmailVerifiedClaim, "true"),
            }),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Type, nameClaim, ClaimsUserAuthorization.GroupsClaim));
    }

    /// <summary>The limits of the token this identity was built from; none for any other identity.</summary>
    /// <exception cref="PersonalTokenRefusedException">Its limits cannot be read, or it is mixed with another identity: it opens nothing.</exception>
    internal static TokenScope? LimitsOf(ClaimsPrincipal user)
    {
        if (!user.Identities.Any(identity => identity.AuthenticationType == Type))
        {
            return null;
        }

        return user.Identities.Count() == 1 && user.FindFirst(SpaceClaim)?.Value is { } space && TeamSpaceId.IsTeamSpace(space)
            && int.TryParse(user.FindFirst(PermissionClaim)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var permission)
            && Enum.IsDefined((TokenAbility)permission)
            ? new TokenScope(new TeamSpaceId(space), (TokenAbility)permission)
            : throw new PersonalTokenRefusedException();
    }
}
